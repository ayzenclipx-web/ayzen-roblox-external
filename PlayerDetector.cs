using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;
using Microsoft.ML.OnnxRuntime;
using Microsoft.ML.OnnxRuntime.Tensors;

namespace RobloxExternalAimbot
{
    internal struct PlayerBox
    {
        public float X1;
        public float Y1;
        public float X2;
        public float Y2;
        public float AimX;
        public float AimY;
        public float Confidence;
        public int Kind;
    }

    // Screen-only player detector. Runs a 320x320 YOLO model (4 classes: ct/cthead/t/thead)
    // on a captured BGRA frame and returns merged player boxes with an aim point (head when the
    // model found one, otherwise the upper part of the body). No game memory is read.
    internal sealed class PlayerDetector : IDisposable
    {
        public const int InputSize = 320;

        private sealed class Raw
        {
            public float X1, Y1, X2, Y2, Conf;
            public int Cls;
        }

        private InferenceSession session;
        private DenseTensor<float> tensor;
        private readonly List<NamedOnnxValue> inputs = new List<NamedOnnxValue>();
        private int anchors;
        private int classCount;
        private bool ready;
        private string error = "";

        public bool Ready { get { return ready; } }
        public string Error { get { return error; } }

        public PlayerDetector(string modelPath)
        {
            try
            {
                if (!File.Exists(modelPath))
                {
                    error = "Modele introuvable : " + Path.GetFileName(modelPath);
                    return;
                }

                SessionOptions opts = new SessionOptions();
                int threads = Environment.ProcessorCount;
                if (threads > 4) threads = 4;
                if (threads < 1) threads = 1;
                opts.IntraOpNumThreads = threads;
                opts.InterOpNumThreads = 1;
                opts.GraphOptimizationLevel = GraphOptimizationLevel.ORT_ENABLE_ALL;

                session = new InferenceSession(modelPath, opts);

                int[] inDims = session.InputMetadata["images"].Dimensions;
                if (inDims.Length != 4 || inDims[0] != 1 || inDims[1] != 3 ||
                    inDims[2] != InputSize || inDims[3] != InputSize)
                {
                    error = "Modele incompatible : entree attendue 1x3x320x320";
                    session.Dispose();
                    session = null;
                    return;
                }

                int[] outDims = session.OutputMetadata["output0"].Dimensions;
                if (outDims.Length != 3 || outDims[0] != 1)
                {
                    error = "Modele incompatible : sortie YOLO attendue";
                    session.Dispose();
                    session = null;
                    return;
                }
                classCount = outDims[1] - 4;
                anchors = outDims[2];
                if (classCount != 4 || anchors <= 0)
                {
                    error = "Modele incompatible : 4 classes joueur attendues";
                    session.Dispose();
                    session = null;
                    return;
                }

                tensor = new DenseTensor<float>(new int[] { 1, 3, InputSize, InputSize });
                inputs.Add(NamedOnnxValue.CreateFromTensor("images", tensor));
                ready = true;
            }
            catch (Exception ex)
            {
                error = "Chargement IA impossible : " + ex.Message;
                ready = false;
                if (session != null)
                {
                    try { session.Dispose(); } catch { }
                    session = null;
                }
            }
        }

        public void Dispose()
        {
            ready = false;
            if (session != null)
            {
                session.Dispose();
                session = null;
            }
        }

        private void FillInput(byte[] bgra, int w, int h, out float scale, out int padX, out int padY)
        {
            float sx = (float)InputSize / w;
            float sy = (float)InputSize / h;
            scale = sx < sy ? sx : sy;
            int nw = (int)Math.Round(w * scale);
            int nh = (int)Math.Round(h * scale);
            if (nw < 1) nw = 1;
            if (nh < 1) nh = 1;
            padX = (InputSize - nw) / 2;
            padY = (InputSize - nh) / 2;

            tensor.Fill(114f / 255f);
            const float inv = 1f / 255f;
            for (int dy = 0; dy < nh; dy++)
            {
                int srcY = (int)((dy + 0.5f) * h / nh);
                if (srcY < 0) srcY = 0;
                else if (srcY >= h) srcY = h - 1;
                int row = srcY * w * 4;
                int outY = padY + dy;
                for (int dx = 0; dx < nw; dx++)
                {
                    int srcX = (int)((dx + 0.5f) * w / nw);
                    if (srcX < 0) srcX = 0;
                    else if (srcX >= w) srcX = w - 1;
                    int p = row + srcX * 4;
                    int outX = padX + dx;
                    tensor[0, 0, outY, outX] = bgra[p + 2] * inv;
                    tensor[0, 1, outY, outX] = bgra[p + 1] * inv;
                    tensor[0, 2, outY, outX] = bgra[p] * inv;
                }
            }
        }

        private static float Iou(Raw a, Raw b)
        {
            float ix1 = a.X1 > b.X1 ? a.X1 : b.X1;
            float iy1 = a.Y1 > b.Y1 ? a.Y1 : b.Y1;
            float ix2 = a.X2 < b.X2 ? a.X2 : b.X2;
            float iy2 = a.Y2 < b.Y2 ? a.Y2 : b.Y2;
            float iw = ix2 - ix1;
            float ih = iy2 - iy1;
            if (iw <= 0f || ih <= 0f) return 0f;
            float inter = iw * ih;
            float ua = (a.X2 - a.X1) * (a.Y2 - a.Y1) + (b.X2 - b.X1) * (b.Y2 - b.Y1) - inter;
            return ua <= 0f ? 0f : inter / ua;
        }

        private static void Nms(List<Raw> src, float iouThreshold, List<Raw> dst)
        {
            src.Sort(delegate(Raw a, Raw b) { return b.Conf.CompareTo(a.Conf); });
            for (int i = 0; i < src.Count; i++)
            {
                Raw cand = src[i];
                bool keep = true;
                for (int j = 0; j < dst.Count; j++)
                {
                    if (Iou(cand, dst[j]) > iouThreshold)
                    {
                        keep = false;
                        break;
                    }
                }
                if (keep) dst.Add(cand);
                if (dst.Count >= 32) break;
            }
        }

        // Returns the number of merged players written into result. Coordinates are in the source
        // frame's pixel space (the FOV crop that was passed to Detect).
        // aimAtHead=false aims at the chest (body centre-x, 35% down from the top of the body box);
        // when only a head box is visible the chest is estimated below it.
        public int Detect(byte[] bgra, int w, int h, float minConfidence, int minHeight,
            bool aimAtHead, List<PlayerBox> result)
        {
            result.Clear();
            if (!ready || session == null || bgra == null || w <= 2 || h <= 2) return 0;

            float scale;
            int padX, padY;
            FillInput(bgra, w, h, out scale, out padX, out padY);

            using (IDisposableReadOnlyCollection<DisposableNamedOnnxValue> res = session.Run(inputs))
            {
                Tensor<float> o = res[0].AsTensor<float>();
                List<Raw> bodies = new List<Raw>();
                List<Raw> heads = new List<Raw>();
                float frameArea = (float)w * h;
                float headMin = minHeight * 0.5f;
                if (headMin < 8f) headMin = 8f;

                for (int a = 0; a < anchors; a++)
                {
                    float best = 0f;
                    int bc = -1;
                    for (int c = 0; c < classCount; c++)
                    {
                        float v = o.GetValue((4 + c) * anchors + a);
                        if (v > best)
                        {
                            best = v;
                            bc = c;
                        }
                    }
                    if (bc < 0 || best < minConfidence) continue;

                    float cx = o.GetValue(0 * anchors + a);
                    float cy = o.GetValue(1 * anchors + a);
                    float bw = o.GetValue(2 * anchors + a);
                    float bh = o.GetValue(3 * anchors + a);
                    if (bw <= 1f || bh <= 1f) continue;

                    float x1 = (cx - bw * 0.5f - padX) / scale;
                    float y1 = (cy - bh * 0.5f - padY) / scale;
                    float x2 = (cx + bw * 0.5f - padX) / scale;
                    float y2 = (cy + bh * 0.5f - padY) / scale;
                    float rw = x2 - x1;
                    float rh = y2 - y1;
                    if (rw <= 1f || rh <= 1f) continue;

                    // Ignore detections that are almost entirely outside the captured FOV.
                    if (x2 < 0f || y2 < 0f || x1 > w || y1 > h) continue;

                    Raw r = new Raw();
                    r.X1 = x1; r.Y1 = y1; r.X2 = x2; r.Y2 = y2;
                    r.Conf = best;
                    r.Cls = bc;

                    bool isHead = (bc == 1 || bc == 3);
                    if (isHead)
                    {
                        if (rh < headMin || rw < headMin * 0.6f) continue;
                        if (rw > rh * 1.9f || rh > rw * 1.9f) continue;
                        if (rw * rh > frameArea * 0.12f) continue;
                        heads.Add(r);
                    }
                    else
                    {
                        if (rh < minHeight) continue;
                        // A humanoid is taller than wide; huge or wide boxes are scene false positives.
                        if (rw > rh * 1.08f) continue;
                        if (rh > h * 0.86f) continue;
                        if (rw > w * 0.72f) continue;
                        if (rw * rh > frameArea * 0.48f) continue;
                        bodies.Add(r);
                    }
                }

                List<Raw> keepBodies = new List<Raw>();
                List<Raw> keepHeads = new List<Raw>();
                Nms(bodies, 0.45f, keepBodies);
                Nms(heads, 0.35f, keepHeads);

                bool[] usedHead = new bool[keepHeads.Count];
                for (int i = 0; i < keepBodies.Count && result.Count < 16; i++)
                {
                    Raw b = keepBodies[i];
                    int bestHead = -1;
                    float bestHeadConf = 0f;
                    for (int j = 0; j < keepHeads.Count; j++)
                    {
                        if (usedHead[j]) continue;
                        Raw hd = keepHeads[j];
                        float hx = (hd.X1 + hd.X2) * 0.5f;
                        float hy = (hd.Y1 + hd.Y2) * 0.5f;
                        float mx = (b.X2 - b.X1) * 0.12f;
                        float my = (b.Y2 - b.Y1) * 0.12f;
                        if (hx >= b.X1 - mx && hx <= b.X2 + mx && hy >= b.Y1 - my && hy <= b.Y2 + my)
                        {
                            if (hd.Conf > bestHeadConf)
                            {
                                bestHeadConf = hd.Conf;
                                bestHead = j;
                            }
                        }
                    }

                    PlayerBox pb = new PlayerBox();
                    pb.X1 = b.X1; pb.Y1 = b.Y1; pb.X2 = b.X2; pb.Y2 = b.Y2;
                    pb.Kind = b.Cls;
                    pb.Confidence = b.Conf;
                    float bodyAimX = (b.X1 + b.X2) * 0.5f;
                    float bodyAimY = b.Y1 + (b.Y2 - b.Y1) * 0.35f;
                    if (bestHead >= 0)
                    {
                        usedHead[bestHead] = true;
                        Raw hd = keepHeads[bestHead];
                        if (aimAtHead)
                        {
                            pb.AimX = (hd.X1 + hd.X2) * 0.5f;
                            pb.AimY = (hd.Y1 + hd.Y2) * 0.5f;
                            if (hd.Conf > pb.Confidence) pb.Confidence = hd.Conf;
                        }
                        else
                        {
                            pb.AimX = bodyAimX;
                            pb.AimY = bodyAimY;
                        }
                    }
                    else
                    {
                        pb.AimX = bodyAimX;
                        pb.AimY = bodyAimY;
                    }
                    ClampAim(ref pb, w, h);
                    result.Add(pb);
                }

                // A distant player may only produce a head box.
                for (int j = 0; j < keepHeads.Count && result.Count < 16; j++)
                {
                    if (usedHead[j]) continue;
                    Raw hd = keepHeads[j];
                    PlayerBox pb = new PlayerBox();
                    pb.X1 = hd.X1; pb.Y1 = hd.Y1; pb.X2 = hd.X2; pb.Y2 = hd.Y2;
                    float hcx = (hd.X1 + hd.X2) * 0.5f;
                    float hcy = (hd.Y1 + hd.Y2) * 0.5f;
                    pb.AimX = hcx;
                    if (aimAtHead)
                    {
                        pb.AimY = hcy;
                    }
                    else
                    {
                        // Head alone: aim just below the head, on the upper chest.
                        float hh = hd.Y2 - hd.Y1;
                        pb.AimY = hd.Y2 + hh * 0.4f;
                    }
                    pb.Confidence = hd.Conf;
                    pb.Kind = hd.Cls;
                    ClampAim(ref pb, w, h);
                    result.Add(pb);
                }
            }
            return result.Count;
        }

        private static void ClampAim(ref PlayerBox pb, int w, int h)
        {
            if (pb.AimX < 1f) pb.AimX = 1f;
            else if (pb.AimX > w - 2f) pb.AimX = w - 2f;
            if (pb.AimY < 1f) pb.AimY = 1f;
            else if (pb.AimY > h - 2f) pb.AimY = h - 2f;
        }
    }
}
