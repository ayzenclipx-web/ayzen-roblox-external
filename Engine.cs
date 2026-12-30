using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;

namespace RobloxExternalAimbot
{
    internal sealed class AimbotStats
    {
        public bool Active;
        public int Stage;
        public bool TargetVisible;
        public bool GameForeground;
        public double Dx;
        public double Dy;
        public int Hz;
        public string GameName = "";
        public string ActivationLabel = "";
        public string PauseLabel = "F1";
        public int Fov;
        public int CenterX;
        public int CenterY;
        public int MonLeft;
        public int MonTop;
        public int MonRight;
        public int MonBottom;
        public string TargetName = "";
        public bool EspAimEnabled;
        public bool EspEnabled;
        public bool EspShowBox;
        public bool EspShowName;
        public bool EspShowDistance;
        public bool EspShowHealth;
        public bool EspShowLines;
        public bool EspBound;
        public bool EspError;
        public string EspStatus = "";
        public int EspTargets;
        public int EspFps;
        public float EspBaseX;
        public float EspBaseY;
        public List<EspEntity> EspEntities = new List<EspEntity>();
        public List<EspPlayerInfo> EspPlayers = new List<EspPlayerInfo>();
        public bool FlyEnabled;
        public bool FlyActive;
        public bool FlyBound;
        public string FlyStatus = "";
        public double FlySpeed;
        public bool TriggerEnabled;
        public bool TriggerFiring;
        public string TriggerStatus = "";
        public bool WallCheck;
        public bool RageEnabled;
        public bool RageActive;
        public bool RageFiring;
        public string RageStatus = "";
        public string RageKeyLabel = "";
        public bool RageAutoFire;
        public bool ShowFovCircle = true;
        public bool SilentFiring;
        public bool SilentEnabled;
        public bool SilentActive;
        public string SilentStatus = "";
        public string SilentTargetName = "";
        public int SilentFov;
        public bool SilentShowFov;
        public bool SilentAutoFire;
        public bool CurveEnabled;
        public bool CurveActive;
        public float CurveProgress;
        public string CurveStyle = "";
        public float CurveStartX;
        public float CurveStartY;
        public float CurveC1X;
        public float CurveC1Y;
        public float CurveC2X;
        public float CurveC2Y;
        public float CurveEndX;
        public float CurveEndY;
    }

    // Aimbot driven only by the targets published by MemoryEsp: no screen capture, no model,
    // no pixel tracking. It picks the ESP entity whose aim point is closest to the crosshair
    // inside the FOV circle and moves the mouse relative to the Roblox client center.
    internal sealed class AimbotEngine : IDisposable
    {
        public const int StagePaused = 0;
        public const int StageNoGame = 1;
        public const int StageWaiting = 2;
        public const int StageAimDisabled = 3;
        public const int StageNoTarget = 4;
        public const int StageTarget = 5;
        public const int StageEspOff = 6;
        public const int StageEspWaiting = 7;
        public const int StageEspError = 8;

        // Used only when a projected aim point is unavailable on an entity.
        private const float FallbackChestFraction = 0.38f;
        private const float FallbackHeadFraction = 0.18f;

        private string configPath;
        private readonly object statsGate = new object();

        private Thread worker;
        private volatile bool running;
        private volatile bool active = true;
        private volatile Settings current;
        private volatile int activationVk;
        private volatile int pauseVk = 0x70;
        private volatile int triggerVk;
        private volatile string triggerKeyLabel = "toujours actif";
        private volatile int rageVk;
        private volatile string rageKeyLabel = "toujours actif";
        private string activationLabel = "RMB";
        private string pauseLabel = "F1";
        private bool timerRaised;

        // Stats written by the worker, read by the UI thread under statsGate.
        private int statStage = StagePaused;
        private bool statTargetVisible;
        private bool statGameForeground;
        private double statDx;
        private double statDy;
        private int statHz;
        private string statGameName = "";
        private int statFov;
        private int statCenterX;
        private int statCenterY;
        private int statMonLeft;
        private int statMonTop;
        private int statMonRight;
        private int statMonBottom;
        private string statTargetName = "";
        private bool statEspAimEnabled;
        private bool statTriggerFiring;
        private string statTriggerStatus = "Trigger désactivé";
        private bool statRageActive;
        private bool statRageFiring;
        private string statRageStatus = "Ragebot désactivé";
        private string statRageKeyLabel = "toujours actif";

        // Fractional mouse accumulator so slow smoothing motions still land on whole pixels.
        private double fracX;
        private double fracY;

        // Memory-driven ESP reader; runs on its own thread against the game's real structures.
        private MemoryEsp esp;
        // External fly writer; own thread, toggled and stopped by the configured fly keys,
        // master-paused by the configured pause key.
        private FlyController fly;

        // Ragebot teleport-behind state machine. Worker-thread only.
        private const int RageTpPhaseNone = 0;
        private const int RageTpPhaseTeleporting = 1;
        private const int RageTpPhaseTurning = 2;
        private const int RageTpPhaseCombat = 3;
        private const float RageTpMinDistance = 1.5f;
        private const float RageTpMaxDistance = 10.0f;
        private const float RageTpMoveThreshold = 1.0f;
        private const int RageTpCooldownMs = 250;
        private const int RageTpFollowDelayMs = 40;
        private const int RageTpTurnTimeoutMs = 700;
        private const int RageTpRequestTimeoutMs = 400;
        private const int RageTpMissingResetMs = 120;
        private const int RageTpCameraStepMs = 20;
        private const double RageTpYawPerPx = 0.0025;
        private const double RageTpPitchPerPx = -0.0025;
        private const double RageTpAimTolRad = 0.015;
        private const int RageTpMaxStepPx = 1200;
        private const float RageTpHeadY = 1.5f;
        private const float RageTpTorsoY = 0.45f;

        private int rageTpPhase = RageTpPhaseNone;
        private string rageTpTarget = "";
        private int rageTpSeq;
        private int rageTpReqAt;
        private float rageTpAnchorX, rageTpAnchorY, rageTpAnchorZ;
        private int rageTpCooldownUntil;
        private int rageTpTurnStartAt;
        private int rageTpNextStepAt;
        private int rageTpMissingAt;
        private bool rageTpMeasureValid;
        private int rageTpLastMoveX;
        private int rageTpLastMoveY;
        private float rageTpPrevYaw;
        private float rageTpPrevPitch;
        private double rageTpYawGain = RageTpYawPerPx;
        private double rageTpPitchGain = RageTpPitchPerPx;
        private bool rageHolding;
        private int rageReleaseAt;
        private int rageNextShotAt = Environment.TickCount;

        // Silent aim: standalone feature. The click is sent while FlyController temporarily
        // points the game camera at the target, then the camera is restored. Hold/cooldown are
        // user settings (SilentHoldMs / SilentCooldownMs) resolved in ApplySettings.
        private volatile int silentVk;
        private volatile string silentKeyLabel = "toujours actif";
        private bool silentHolding;
        private bool silentClickSent;
        private int silentReleaseAt;
        private int silentNextShotAt = Environment.TickCount;
        private bool statShowFovCircle = true;
        private bool statSilentFiring;
        private bool statSilentActive;
        private string statSilentStatus = "Silent aim désactivé";
        private string statSilentTargetName = "";
        // Curved tracer state: one shot = one cubic Bezier from weapon anchor to aim point.
        private bool curveOn;
        private int curveStartAt;
        private int curveDurationMs = 240;
        private float curveSx, curveSy, curveC1X, curveC1Y, curveC2X, curveC2Y, curveEx, curveEy;
        private string curveStyle = BulletCurve.StyleArc;
        private bool statCurveActive;
        private float statCurveProgress;
        private float statCurveSx, statCurveSy, statCurveC1X, statCurveC1Y, statCurveC2X, statCurveC2Y, statCurveEx, statCurveEy;
        private string statCurveStyle = BulletCurve.StyleArc;

        public event EventHandler ActiveChanged;

        public AimbotEngine(string configPath)
        {
            this.configPath = configPath;
            current = Settings.Load(configPath);
            string label;
            activationVk = ResolveActivation(current.Activation, out label);
            activationLabel = Lang.T(label);
            pauseVk = KeyNames.ResolveVk(current.PauseKey, "F1");
            pauseLabel = Lang.T(KeyNames.LabelOf(current.PauseKey, "F1"));
            string tlabel;
            triggerVk = ResolveActivation(Settings.NormalizeTriggerKey(current.TriggerKey), out tlabel);
            triggerKeyLabel = Lang.T(tlabel);
            string rlabel;
            rageVk = ResolveActivation(Settings.NormalizeTriggerKey(current.RageKey), out rlabel);
            rageKeyLabel = Lang.T(rlabel);
            string slabel;
            silentVk = ResolveActivation(Settings.NormalizeTriggerKey(current.SilentKey), out slabel);
            silentKeyLabel = Lang.T(slabel);
        }

        public string ConfigPath { get { return configPath; } }

        // Profile switch: the engine keeps reading/writing this file on next save/reload.
        public void SetConfigPath(string path)
        {
            if (string.IsNullOrEmpty(path)) return;
            configPath = path;
        }
        public bool IsActive { get { return active; } }

        public void Start()
        {
            if (worker != null) return;
            running = true;

            uint timerRes = NativeMethods.timeBeginPeriod(1);
            timerRaised = timerRes == 0;

            // Profiles live under <app>\config, so offsets must also resolve from the parent folder.
            string espDir = Path.GetDirectoryName(Path.GetFullPath(configPath));
            string espPath = Path.Combine(espDir, "esp_offsets.ini");
            if (!File.Exists(espPath))
            {
                DirectoryInfo parent = Directory.GetParent(espDir);
                if (parent != null)
                {
                    string alt = Path.Combine(parent.FullName, "esp_offsets.ini");
                    if (File.Exists(alt)) espPath = alt;
                }
            }
            esp = new MemoryEsp(espPath);
            esp.ApplySettings(current);
            esp.Start();

            fly = new FlyController(espPath);
            fly.ApplySettings(current);
            fly.SetMasterActive(active);
            fly.Start();

            worker = new Thread(WorkerLoop);
            worker.IsBackground = true;
            worker.Name = "aimbot-esp-worker";
            worker.Start();
        }

        public void Stop()
        {
            running = false;

            Thread w = worker;
            if (w != null)
            {
                w.Join(1500);
                worker = null;
            }
            if (timerRaised)
            {
                NativeMethods.timeEndPeriod(1);
                timerRaised = false;
            }
            FlyController f = fly;
            fly = null;
            if (f != null) f.Dispose();

            MemoryEsp e = esp;
            esp = null;
            if (e != null) e.Dispose();
        }

        public void Dispose()
        {
            Stop();
        }

        public void SetActive(bool on)
        {
            if (active == on) return;
            active = on;
            FlyController f = fly;
            if (f != null) f.SetMasterActive(on);
            RaiseActiveChanged();
        }

        public void ApplySettings(Settings s)
        {
            if (s == null) return;
            Settings c = s.Clone();
            string label;
            int vk = ResolveActivation(c.Activation, out label);
            pauseVk = KeyNames.ResolveVk(c.PauseKey, "F1");
            string tlabel;
            triggerVk = ResolveActivation(Settings.NormalizeTriggerKey(c.TriggerKey), out tlabel);
            triggerKeyLabel = Lang.T(tlabel);
            string rlabel;
            rageVk = ResolveActivation(Settings.NormalizeTriggerKey(c.RageKey), out rlabel);
            rageKeyLabel = Lang.T(rlabel);
            string slabel;
            silentVk = ResolveActivation(Settings.NormalizeTriggerKey(c.SilentKey), out slabel);
            silentKeyLabel = Lang.T(slabel);
            current = c;
            activationVk = vk;
            lock (statsGate)
            {
                activationLabel = Lang.T(label);
                pauseLabel = Lang.T(KeyNames.LabelOf(c.PauseKey, "F1"));
                statRageKeyLabel = Lang.T(rlabel);
            }
            MemoryEsp e = esp;
            if (e != null) e.ApplySettings(c);
            FlyController f = fly;
            if (f != null) f.ApplySettings(c);
        }

        public AimbotStats GetStats()
        {
            AimbotStats st = new AimbotStats();
            MemoryEsp e = esp;
            EspSnapshot es = e != null ? e.GetSnapshot() : null;
            FlyController f = fly;
            FlyStats fs = f != null ? f.GetStats() : null;
            Settings cs = current;
            lock (statsGate)
            {
                st.Active = active;
                st.Stage = statStage;
                st.TargetVisible = statTargetVisible;
                st.GameForeground = statGameForeground;
                st.Dx = statDx;
                st.Dy = statDy;
                st.Hz = statHz;
                st.GameName = statGameName;
                st.ActivationLabel = activationLabel;
                st.PauseLabel = pauseLabel;
                st.Fov = statFov;
                st.CenterX = statCenterX;
                st.CenterY = statCenterY;
                st.MonLeft = statMonLeft;
                st.MonTop = statMonTop;
                st.MonRight = statMonRight;
                st.MonBottom = statMonBottom;
                st.TargetName = statTargetName;
                st.EspAimEnabled = statEspAimEnabled;
                st.TriggerFiring = statTriggerFiring;
                st.TriggerStatus = statTriggerStatus ?? "";
                st.RageActive = statRageActive;
                st.RageFiring = statRageFiring;
                st.ShowFovCircle = statShowFovCircle;
                st.SilentFiring = statSilentFiring;
                st.SilentActive = statSilentActive;
                st.SilentStatus = statSilentStatus ?? "";
                st.SilentTargetName = statSilentTargetName ?? "";
                st.CurveActive = statCurveActive;
                st.CurveProgress = statCurveProgress;
                st.CurveStartX = statCurveSx;
                st.CurveStartY = statCurveSy;
                st.CurveC1X = statCurveC1X;
                st.CurveC1Y = statCurveC1Y;
                st.CurveC2X = statCurveC2X;
                st.CurveC2Y = statCurveC2Y;
                st.CurveEndX = statCurveEx;
                st.CurveEndY = statCurveEy;
                st.CurveStyle = statCurveStyle ?? BulletCurve.StyleArc;
                st.RageStatus = statRageStatus ?? "";
                st.RageKeyLabel = statRageKeyLabel ?? "";
                st.EspEnabled = cs != null && cs.EspEnabled;
                if (cs != null)
                {
                    st.TriggerEnabled = cs.TriggerEnabled;
                    st.WallCheck = cs.WallCheck;
                    st.RageEnabled = cs.RageEnabled;
                    st.RageAutoFire = cs.RageAutoFire;
                    st.SilentEnabled = cs.SilentAim;
                    st.SilentFov = cs.SilentFov;
                    st.SilentShowFov = cs.SilentShowFov;
                    st.SilentAutoFire = cs.SilentAutoFire;
                    st.CurveEnabled = cs.CurveEnabled;
                }
                if (cs != null)
                {
                    st.FlyEnabled = cs.FlyEnabled;
                    st.FlySpeed = cs.FlySpeed;
                    st.EspShowBox = cs.EspShowBox;
                    st.EspShowName = cs.EspShowName;
                    st.EspShowDistance = cs.EspShowDistance;
                    st.EspShowHealth = cs.EspShowHealth;
                    st.EspShowLines = cs.EspShowLines;
                }
                if (es != null)
                {
                    st.EspBound = es.Bound;
                    st.EspError = es.Error;
                    st.EspStatus = es.Status ?? "";
                    st.EspBaseX = es.BaseX;
                    st.EspBaseY = es.BaseY;
                    st.EspFps = es.Fps;
                    // es is a private clone owned by this stats object, so hand the lists over
                    // instead of copying every entity again on each render frame.
                    st.EspEntities = es.Entities;
                    st.EspPlayers = es.Players;
                    st.EspTargets = es.Entities.Count;
                }
                if (fs != null)
                {
                    st.FlyActive = fs.Active;
                    st.FlyBound = fs.Bound;
                    st.FlyStatus = fs.Status ?? "";
                }
            }
            return st;
        }

        private void RaiseActiveChanged()
        {
            EventHandler h = ActiveChanged;
            if (h != null) h(this, EventArgs.Empty);
        }

        private static bool KeyDown(int vk)
        {
            return (NativeMethods.GetAsyncKeyState(vk) & 0x8000) != 0;
        }

        private static double Sqr(double v)
        {
            return v * v;
        }

        private static bool IsValidEspTarget(EspEntity ent)
        {
            if (ent == null || ent.IsLocal) return false;
            if (!(ent.Health > 0f)) return false;
            if (!MemoryEsp.IsFinite(ent.X1) || !MemoryEsp.IsFinite(ent.Y1) ||
                !MemoryEsp.IsFinite(ent.X2) || !MemoryEsp.IsFinite(ent.Y2)) return false;
            if (ent.X2 - ent.X1 < 2f || ent.Y2 - ent.Y1 < 5f) return false;
            return true;
        }

        internal static void GetEspAimPoint(EspEntity ent, bool aimAtHead, out double ax, out double ay)
        {
            float x = aimAtHead ? ent.AimHeadX : ent.AimTorsoX;
            float y = aimAtHead ? ent.AimHeadY : ent.AimTorsoY;
            if (!MemoryEsp.IsFinite(x) || !MemoryEsp.IsFinite(y))
            {
                float h = ent.Y2 - ent.Y1;
                x = (ent.X1 + ent.X2) * 0.5f;
                y = ent.Y1 + h * (aimAtHead ? FallbackHeadFraction : FallbackChestFraction);
            }
            ax = x;
            ay = y;
        }

        internal static bool IsOccluded(EspEntity ent, bool aimAtHead)
        {
            if (ent == null) return true;
            return aimAtHead ? !ent.VisibleHead : !ent.VisibleTorso;
        }

        internal static int FindBestEspTarget(List<EspEntity> entities, int ccx, int ccy, int fov,
            bool aimAtHead, out double aimX, out double aimY)
        {
            return FindBestEspTarget(entities, ccx, ccy, fov, aimAtHead, false, out aimX, out aimY);
        }

        // Closest ESP target to the crosshair whose aim point is inside the FOV circle.
        internal static int FindBestEspTarget(List<EspEntity> entities, int ccx, int ccy, int fov,
            bool aimAtHead, bool wallCheck, out double aimX, out double aimY)
        {
            aimX = 0.0;
            aimY = 0.0;
            int best = -1;
            double bestD = (double)fov * fov;
            if (entities == null) return -1;

            for (int i = 0; i < entities.Count; i++)
            {
                EspEntity ent = entities[i];
                if (!IsValidEspTarget(ent)) continue;
                if (wallCheck && IsOccluded(ent, aimAtHead)) continue;
                double ax, ay;
                GetEspAimPoint(ent, aimAtHead, out ax, out ay);
                double d = Sqr(ax - ccx) + Sqr(ay - ccy);
                if (d <= bestD)
                {
                    bestD = d;
                    best = i;
                    aimX = ax;
                    aimY = ay;
                }
            }
            return best;
        }

        // Triggerbot: nearest hostile ESP entity whose aim point sits inside the trigger FOV
        // circle around the crosshair. Friendly entities and the local player are skipped.
        internal static int FindBestTriggerTarget(List<EspEntity> entities, int ccx, int ccy, int fov,
            bool aimAtHead, out double aimX, out double aimY)
        {
            return FindBestTriggerTarget(entities, ccx, ccy, fov, aimAtHead, false, out aimX, out aimY);
        }

        internal static int FindBestTriggerTarget(List<EspEntity> entities, int ccx, int ccy, int fov,
            bool aimAtHead, bool wallCheck, out double aimX, out double aimY)
        {
            aimX = 0.0;
            aimY = 0.0;
            int best = -1;
            double bestD = (double)fov * fov;
            if (entities == null) return -1;
            for (int i = 0; i < entities.Count; i++)
            {
                EspEntity ent = entities[i];
                if (!IsValidEspTarget(ent) || ent.Friendly) continue;
                if (wallCheck && IsOccluded(ent, aimAtHead)) continue;
                double ax, ay;
                GetEspAimPoint(ent, aimAtHead, out ax, out ay);
                double d = Sqr(ax - ccx) + Sqr(ay - ccy);
                if (d <= bestD)
                {
                    bestD = d;
                    best = i;
                    aimX = ax;
                    aimY = ay;
                }
            }
            return best;
        }

        // Ragebot target: hostile ESP entity inside the rage FOV circle, ranked by the chosen
        // priority (crosshair distance, world distance, or lowest remaining health).
        internal static int FindBestRageTarget(List<EspEntity> entities, int ccx, int ccy, int fov,
            bool aimAtHead, bool wallCheck, string priority, out double aimX, out double aimY)
        {
            aimX = 0.0;
            aimY = 0.0;
            int best = -1;
            double bestPrimary = double.MaxValue;
            double bestTie = double.MaxValue;
            double fovSq = (double)fov * fov;
            if (entities == null) return -1;
            string mode = Settings.NormalizeRagePriority(priority);
            for (int i = 0; i < entities.Count; i++)
            {
                EspEntity ent = entities[i];
                if (!IsValidEspTarget(ent) || ent.Friendly) continue;
                if (wallCheck && IsOccluded(ent, aimAtHead)) continue;
                double ax, ay;
                GetEspAimPoint(ent, aimAtHead, out ax, out ay);
                double d = Sqr(ax - ccx) + Sqr(ay - ccy);
                if (d > fovSq) continue;
                double primary;
                double tie;
                if (mode == "DISTANCE")
                {
                    primary = (MemoryEsp.IsFinite(ent.Distance) && ent.Distance >= 0f) ? (double)ent.Distance : double.MaxValue;
                    tie = d;
                }
                else if (mode == "HEALTH")
                {
                    primary = ent.Health;
                    tie = d;
                }
                else
                {
                    primary = d;
                    tie = MemoryEsp.IsFinite(ent.Distance) ? (double)ent.Distance : double.MaxValue;
                }
                if (primary < bestPrimary || (primary == bestPrimary && tie < bestTie))
                {
                    bestPrimary = primary;
                    bestTie = tie;
                    best = i;
                    aimX = ax;
                    aimY = ay;
                }
            }
            return best;
        }

        internal static bool IsValidTeleportTarget(EspEntity ent)
        {
            if (ent == null || ent.IsLocal || ent.Friendly) return false;
            if (!(ent.Health > 0f)) return false;
            if (!ent.HasWorldPos) return false;
            if (!MemoryEsp.IsFinite(ent.WorldX) || !MemoryEsp.IsFinite(ent.WorldY) || !MemoryEsp.IsFinite(ent.WorldZ)) return false;
            return true;
        }

        private static EspEntity FindTeleportTargetByName(List<EspEntity> all, string name)
        {
            if (all == null || string.IsNullOrEmpty(name)) return null;
            for (int i = 0; i < all.Count; i++)
            {
                EspEntity ent = all[i];
                if (ent == null) continue;
                if (!string.Equals(ent.Name ?? "", name, StringComparison.Ordinal)) continue;
                if (!IsValidTeleportTarget(ent)) return null;
                return ent;
            }
            return null;
        }

        // Picks the next teleport target from every living hostile player known to memory,
        // on-screen or not. CROSSHAIR ranks by angle from the camera look vector when the
        // camera basis is readable, and falls back to world distance otherwise.
        internal static int FindBestTeleportTarget(List<EspEntity> all, bool aimAtHead, string priority, EspSnapshot snap)
        {
            int best = -1;
            double bestPrimary = double.MaxValue;
            double bestTie = double.MaxValue;
            if (all == null) return -1;
            string mode = Settings.NormalizeRagePriority(priority);
            float yOff = aimAtHead ? RageTpHeadY : RageTpTorsoY;
            for (int i = 0; i < all.Count; i++)
            {
                EspEntity ent = all[i];
                if (!IsValidTeleportTarget(ent)) continue;
                double dist = (MemoryEsp.IsFinite(ent.Distance) && ent.Distance >= 0f) ? (double)ent.Distance : double.MaxValue;
                double primary;
                double tie;
                if (mode == "DISTANCE")
                {
                    primary = dist;
                    tie = ent.Health;
                }
                else if (mode == "HEALTH")
                {
                    primary = ent.Health;
                    tie = dist;
                }
                else
                {
                    double angle = double.MaxValue;
                    if (snap != null && snap.CamValid)
                    {
                        double dx = (double)ent.WorldX - snap.CamX;
                        double dy = ((double)ent.WorldY + yOff) - snap.CamY;
                        double dz = (double)ent.WorldZ - snap.CamZ;
                        double len = Math.Sqrt(dx * dx + dy * dy + dz * dz);
                        if (len > 1e-4)
                        {
                            double dot = (dx * snap.CamLookX + dy * snap.CamLookY + dz * snap.CamLookZ) / len;
                            if (dot > 1.0) dot = 1.0;
                            else if (dot < -1.0) dot = -1.0;
                            angle = Math.Acos(dot);
                        }
                        else
                        {
                            angle = 0.0;
                        }
                    }
                    primary = angle < double.MaxValue ? angle : dist;
                    tie = dist;
                }
                if (primary < bestPrimary || (primary == bestPrimary && tie < bestTie))
                {
                    bestPrimary = primary;
                    bestTie = tie;
                    best = i;
                }
            }
            return best;
        }

        private static double WrapAngle(double a)
        {
            while (a > Math.PI) a -= 2.0 * Math.PI;
            while (a < -Math.PI) a += 2.0 * Math.PI;
            return a;
        }

        private static void SendLeftButton(bool down)
        {
            NativeMethods.INPUT[] inputs = new NativeMethods.INPUT[1];
            inputs[0].type = 0;
            inputs[0].mi.dx = 0;
            inputs[0].mi.dy = 0;
            inputs[0].mi.mouseData = 0;
            inputs[0].mi.dwFlags = down ? NativeMethods.MOUSEEVENTF_LEFTDOWN : NativeMethods.MOUSEEVENTF_LEFTUP;
            inputs[0].mi.time = 0;
            inputs[0].mi.dwExtraInfo = IntPtr.Zero;
            NativeMethods.SendInput(1, inputs, Marshal.SizeOf(typeof(NativeMethods.INPUT)));
        }

        private static void ReleaseTrigger(ref bool holding, ref bool tracking, int now, int cooldown, ref int nextShotAt)
        {
            if (holding)
            {
                SendLeftButton(false);
                if (cooldown < 1) cooldown = 1;
                nextShotAt = unchecked(now + cooldown);
            }
            holding = false;
            tracking = false;
        }

        private void ResetRageTeleportState()
        {
            rageTpPhase = RageTpPhaseNone;
            rageTpTarget = "";
            rageTpSeq = 0;
            rageTpReqAt = 0;
            rageTpMissingAt = 0;
            rageTpMeasureValid = false;
            rageTpLastMoveX = 0;
            rageTpLastMoveY = 0;
        }

        private void BeginRageTeleport(Settings s, EspEntity target, int now, FlyController flyCtl)
        {
            if (flyCtl == null || target == null) return;
            float dist = (float)s.RageTeleportDistance;
            if (dist < RageTpMinDistance) dist = RageTpMinDistance;
            if (dist > RageTpMaxDistance) dist = RageTpMaxDistance;
            rageTpSeq = flyCtl.RequestRageTeleport(target.WorldX, target.WorldY, target.WorldZ,
                target.HasFacing, target.ForwardX, target.ForwardZ, dist);
            rageTpReqAt = now;
            rageTpAnchorX = target.WorldX;
            rageTpAnchorY = target.WorldY;
            rageTpAnchorZ = target.WorldZ;
            rageTpPhase = RageTpPhaseTeleporting;
            rageTpMissingAt = 0;
            rageTpMeasureValid = false;
            rageTpLastMoveX = 0;
            rageTpLastMoveY = 0;
        }

        // Closed-loop camera turn: reads the camera basis from the ESP snapshot, measures how
        // far the look vector is from the locked target's aim point, and nudges the mouse at
        // most once per RageTpCameraStepMs. Mouse gain adapts from the observed rotation.
        private bool UpdateRageCameraServo(Settings s, EspSnapshot snap, EspEntity target, int now)
        {
            if (snap == null || !snap.CamValid) return true;
            if (target == null || !target.HasWorldPos) return true;
            if (unchecked(now - rageTpNextStepAt) < 0) return false;

            double curYaw = Math.Atan2(snap.CamLookX, -snap.CamLookZ);
            double cy = snap.CamLookY;
            if (cy > 1.0) cy = 1.0; else if (cy < -1.0) cy = -1.0;
            double curPitch = Math.Asin(cy);

            if (rageTpMeasureValid)
            {
                double dYaw = WrapAngle(curYaw - rageTpPrevYaw);
                if (rageTpLastMoveX != 0 && Math.Abs(rageTpLastMoveX) >= 6 &&
                    Math.Abs(dYaw) > 1e-4 && Math.Abs(dYaw) < 1.0)
                {
                    double g = dYaw / rageTpLastMoveX;
                    if (g > 0.0002 && g < 0.05)
                    {
                        rageTpYawGain = rageTpYawGain * 0.5 + g * 0.5;
                        if (rageTpYawGain < 0.0002) rageTpYawGain = 0.0002;
                        if (rageTpYawGain > 0.05) rageTpYawGain = 0.05;
                    }
                }
                double dPitch = curPitch - rageTpPrevPitch;
                if (rageTpLastMoveY != 0 && Math.Abs(rageTpLastMoveY) >= 6 &&
                    Math.Abs(dPitch) > 1e-4 && Math.Abs(dPitch) < 1.0)
                {
                    double g = dPitch / rageTpLastMoveY;
                    if (g < -0.0002 && g > -0.05)
                    {
                        rageTpPitchGain = rageTpPitchGain * 0.5 + g * 0.5;
                        if (rageTpPitchGain < -0.05) rageTpPitchGain = -0.05;
                        if (rageTpPitchGain > -0.0002) rageTpPitchGain = -0.0002;
                    }
                }
            }

            double aimY = (double)target.WorldY + (s.RageAtHead ? RageTpHeadY : RageTpTorsoY);
            double dx = (double)target.WorldX - snap.CamX;
            double dy = aimY - snap.CamY;
            double dz = (double)target.WorldZ - snap.CamZ;
            double horiz = Math.Sqrt(dx * dx + dz * dz);
            double desiredYaw = Math.Atan2(dx, -dz);
            double desiredPitch = Math.Atan2(dy, horiz);
            double yawErr = WrapAngle(desiredYaw - curYaw);
            double pitchErr = desiredPitch - curPitch;

            if (Math.Abs(yawErr) <= RageTpAimTolRad && Math.Abs(pitchErr) <= RageTpAimTolRad)
            {
                rageTpMeasureValid = false;
                rageTpLastMoveX = 0;
                rageTpLastMoveY = 0;
                return true;
            }

            int moveX = (int)Math.Round((yawErr * 0.9) / rageTpYawGain);
            int moveY = (int)Math.Round((pitchErr * 0.9) / rageTpPitchGain);
            if (moveX > RageTpMaxStepPx) moveX = RageTpMaxStepPx;
            else if (moveX < -RageTpMaxStepPx) moveX = -RageTpMaxStepPx;
            if (moveY > RageTpMaxStepPx) moveY = RageTpMaxStepPx;
            else if (moveY < -RageTpMaxStepPx) moveY = -RageTpMaxStepPx;
            if (moveX == 0 && moveY == 0)
            {
                rageTpMeasureValid = false;
                return true;
            }

            rageTpPrevYaw = (float)curYaw;
            rageTpPrevPitch = (float)curPitch;
            rageTpLastMoveX = moveX;
            rageTpLastMoveY = moveY;
            rageTpMeasureValid = true;
            rageTpNextStepAt = unchecked(now + RageTpCameraStepMs);
            MoveMouseSnap(moveX, moveY);
            return false;
        }

        private void PulseRageFire(Settings s, int now, out bool firing)
        {
            firing = false;
            if (!s.RageAutoFire) return;
            int interval = s.RageFireIntervalMs;
            if (interval < 20) interval = 20;
            int hold = interval / 2;
            if (hold < 10) hold = 10;
            if (hold > interval) hold = interval;
            if (rageHolding && unchecked(now - rageReleaseAt) >= 0)
            {
                SendLeftButton(false);
                rageHolding = false;
            }
            if (!rageHolding && unchecked(now - rageNextShotAt) >= 0)
            {
                SendLeftButton(true);
                rageHolding = true;
                rageReleaseAt = unchecked(now + hold);
                rageNextShotAt = unchecked(now + interval);
            }
            firing = rageHolding;
        }

        private void ReleaseRageFire()
        {
            if (rageHolding)
            {
                SendLeftButton(false);
                rageHolding = false;
            }
        }

        // Automatic teleport-behind ragebot tick: lock a target from AllEntities, ask the fly
        // worker to place the character behind it, turn the camera onto it, then snap and pulse
        // the trigger until it dies. When it disappears the next target is picked in the same flow.
        private bool TickRageTeleport(Settings s, EspSnapshot snap, int gx, int gy, int now,
            FlyController flyCtl, out int stage, out bool found, out double dx, out double dy,
            out string targetName, out bool rageActive, out bool rageFiring, out string status)
        {
            stage = StageNoTarget;
            found = false;
            dx = 0.0;
            dy = 0.0;
            targetName = "";
            rageActive = false;
            rageFiring = false;
            status = "Ragebot · aucune cible";

            List<EspEntity> all = snap != null ? snap.AllEntities : null;
            if (all == null || all.Count == 0)
            {
                ResetRageTeleportState();
                return false;
            }

            EspEntity target = rageTpPhase != RageTpPhaseNone ? FindTeleportTargetByName(all, rageTpTarget) : null;
            if (rageTpPhase != RageTpPhaseNone && target == null)
            {
                ResetRageTeleportState();
                rageTpCooldownUntil = unchecked(now + RageTpCooldownMs);
                ReleaseRageFire();
            }
            if (rageTpPhase == RageTpPhaseNone)
            {
                if (unchecked(now - rageTpCooldownUntil) < 0)
                {
                    status = "Ragebot · recherche de cible";
                    return false;
                }
                int pick = FindBestTeleportTarget(all, s.RageAtHead, s.RagePriority, snap);
                if (pick < 0)
                {
                    ResetRageTeleportState();
                    return false;
                }
                target = all[pick];
                rageTpTarget = target.Name ?? "";
                BeginRageTeleport(s, target, now, flyCtl);
                if (rageTpPhase == RageTpPhaseNone)
                {
                    ResetRageTeleportState();
                    return false;
                }
            }

            targetName = rageTpTarget;
            if (target != null && rageTpPhase != RageTpPhaseTeleporting &&
                unchecked(now - rageTpCooldownUntil) >= 0)
            {
                float mx = target.WorldX - rageTpAnchorX;
                float my = target.WorldY - rageTpAnchorY;
                float mz = target.WorldZ - rageTpAnchorZ;
                if (mx * mx + my * my + mz * mz > RageTpMoveThreshold * RageTpMoveThreshold)
                {
                    BeginRageTeleport(s, target, now, flyCtl);
                }
            }
            if (target == null)
            {
                ResetRageTeleportState();
                status = "Ragebot · cible perdue";
                return false;
            }

            if (rageTpPhase == RageTpPhaseTeleporting)
            {
                int applied = flyCtl != null ? flyCtl.RageTeleportAppliedSeq() : 0;
                if (rageTpSeq != 0 && applied >= rageTpSeq)
                {
                    if (flyCtl != null && flyCtl.RageTeleportLastOk())
                    {
                        rageTpPhase = RageTpPhaseTurning;
                        rageTpTurnStartAt = now;
                        rageTpNextStepAt = unchecked(now + RageTpFollowDelayMs);
                        rageTpMeasureValid = false;
                        rageTpLastMoveX = 0;
                        rageTpLastMoveY = 0;
                        rageTpCooldownUntil = unchecked(now + RageTpCooldownMs);
                    }
                    else
                    {
                        ResetRageTeleportState();
                        rageTpCooldownUntil = unchecked(now + RageTpCooldownMs);
                        status = "Ragebot · téléportation refusée";
                        return false;
                    }
                }
                else if (unchecked(now - rageTpReqAt) > RageTpRequestTimeoutMs)
                {
                    ResetRageTeleportState();
                    rageTpCooldownUntil = unchecked(now + RageTpCooldownMs);
                    status = "Ragebot · téléportation indisponible";
                    return false;
                }
                else
                {
                    status = "Ragebot · téléportation derrière " + targetName;
                    return false;
                }
            }

            if (rageTpPhase == RageTpPhaseTurning)
            {
                bool aligned = UpdateRageCameraServo(s, snap, target, now);
                if (!aligned && unchecked(now - rageTpTurnStartAt) <= RageTpTurnTimeoutMs)
                {
                    status = "Ragebot · alignement derrière " + targetName;
                    return false;
                }
                rageTpPhase = RageTpPhaseCombat;
            }

            EspEntity screenTarget = null;
            if (snap.Entities != null)
            {
                for (int i = 0; i < snap.Entities.Count; i++)
                {
                    EspEntity ent = snap.Entities[i];
                    if (ent == null || ent.IsLocal || ent.Friendly) continue;
                    if (!(ent.Health > 0f)) continue;
                    if (!string.Equals(ent.Name ?? "", rageTpTarget, StringComparison.Ordinal)) continue;
                    screenTarget = ent;
                    break;
                }
            }
            if (screenTarget == null || !IsValidEspTarget(screenTarget))
            {
                if (rageTpMissingAt == 0) rageTpMissingAt = now;
                if (unchecked(now - rageTpMissingAt) > RageTpMissingResetMs)
                {
                    if (snap.CamValid)
                    {
                        rageTpPhase = RageTpPhaseTurning;
                        rageTpTurnStartAt = now;
                        rageTpNextStepAt = unchecked(now + RageTpFollowDelayMs);
                        rageTpMeasureValid = false;
                        rageTpLastMoveX = 0;
                        rageTpLastMoveY = 0;
                    }
                    else
                    {
                        BeginRageTeleport(s, target, now, flyCtl);
                    }
                    rageTpMissingAt = 0;
                }
                status = "Ragebot · cible hors écran";
                return false;
            }
            rageTpMissingAt = 0;

            if (s.WallCheck && IsOccluded(screenTarget, s.RageAtHead))
            {
                status = "Ragebot · cible masquée " + targetName;
                return false;
            }

            double ax, ay;
            GetEspAimPoint(screenTarget, s.RageAtHead, out ax, out ay);
            dx = ax - gx;
            dy = ay - gy;
            MoveMouseSnap(dx, dy);
            stage = StageTarget;
            found = true;
            rageActive = true;
            if (s.RageAutoFire)
            {
                bool firing;
                PulseRageFire(s, now, out firing);
                rageFiring = firing;
                status = (firing ? "Ragebot · tir sur " : "Ragebot · verrouillé sur ") + targetName;
            }
            else
            {
                status = "Ragebot · verrouillé sur " + targetName;
            }
            return true;
        }

        private void WorkerLoop()
        {
            bool pauseWas = false;
            int tickCount = 0;
            int rateStart = Environment.TickCount;
            bool trigHolding = false;
            bool trigTracking = false;
            int trigAcquiredAt = 0;
            int trigReleaseAt = 0;
            int trigNextShotAt = Environment.TickCount;
            rageHolding = false;
            rageReleaseAt = 0;
            rageNextShotAt = Environment.TickCount;
            rageTpCooldownUntil = 0;
            ResetRageTeleportState();

            while (running)
            {
                int now = Environment.TickCount;

                int pauseKey = pauseVk;
                bool pauseDown = pauseKey != 0 && KeyDown(pauseKey);
                if (pauseDown && !pauseWas)
                {
                    active = !active;
                    FlyController fc = fly;
                    if (fc != null) fc.SetMasterActive(active);
                    RaiseActiveChanged();
                }
                pauseWas = pauseDown;

                Settings s = current;
                if (s == null)
                {
                    Thread.Sleep(10);
                    continue;
                }
                int vk = activationVk;

                int stage = StagePaused;
                bool found = false;
                double dx = 0, dy = 0;
                string targetName = "";
                int gx = 0, gy = 0;
                NativeMethods.RECT mon = new NativeMethods.RECT();
                string gameName = "";

                IntPtr hwnd;
                bool view = TryGetGameView(s.AimOnlyInRoblox, out hwnd, out gx, out gy, out mon, out gameName);

                EspSnapshot snap = null;
                MemoryEsp espReader = esp;
                if (s.EspEnabled && espReader != null) snap = espReader.GetSnapshot();

                bool rageActive = false;
                bool rageFiring = false;
                string rageStatus = s.RageEnabled ? "Ragebot prêt" : "Ragebot désactivé";
                bool silentTargetActive = false;
                bool silentFiring = false;
                string silentStatus = "Silent aim désactivé";
                string silentTargetName = "";

                if (active)
                {
                    if (s.RageEnabled)
                    {
                        if (!view)
                        {
                            stage = StageNoGame;
                            rageStatus = "Ragebot · Roblox non détecté au premier plan";
                        }
                        else if (!s.EspEnabled)
                        {
                            stage = StageEspOff;
                            rageStatus = "Ragebot · ESP mémoire désactivé";
                        }
                        else if (snap == null || !snap.Bound)
                        {
                            stage = StageEspWaiting;
                            rageStatus = "Ragebot · ESP mémoire en attente de Roblox…";
                        }
                        else if (snap.Error)
                        {
                            stage = StageEspError;
                            rageStatus = "Ragebot · ESP : erreur mémoire";
                        }
                        else
                        {
                            int rvk = rageVk;
                            string rlabel = rageKeyLabel;
                            if (rvk != 0 && !KeyDown(rvk))
                            {
                                ResetRageTeleportState();
                                stage = StageWaiting;
                                rageStatus = "Ragebot prêt · maintiens " + rlabel;
                            }
                            else if (s.RageTeleport)
                            {
                                int tpStage;
                                bool tpFound, tpActive, tpFiring;
                                double tpDx, tpDy;
                                string tpName, tpStatus;
                                FlyController flyCtl = fly;
                                TickRageTeleport(s, snap, gx, gy, now, flyCtl, out tpStage, out tpFound,
                                    out tpDx, out tpDy, out tpName, out tpActive, out tpFiring, out tpStatus);
                                stage = tpStage;
                                found = tpFound;
                                dx = tpDx;
                                dy = tpDy;
                                targetName = tpName;
                                rageActive = tpActive;
                                rageFiring = tpFiring;
                                rageStatus = tpStatus;
                            }
                            else if (snap.Entities == null || snap.Entities.Count == 0)
                            {
                                stage = StageNoTarget;
                                rageStatus = "Ragebot · aucune cible ESP";
                            }
                            else
                            {
                                double rax, ray;
                                int rpick = FindBestRageTarget(snap.Entities, gx, gy, s.RageFov, s.RageAtHead,
                                    s.WallCheck, s.RagePriority, out rax, out ray);
                                if (rpick < 0)
                                {
                                    stage = StageNoTarget;
                                    rageStatus = "Ragebot · aucune cible dans le FOV";
                                }
                                else
                                {
                                    EspEntity rt = snap.Entities[rpick];
                                    targetName = rt.Name ?? "";
                                    dx = rax - gx;
                                    dy = ray - gy;
                                    MoveMouseSnap(dx, dy);
                                    stage = StageTarget;
                                    found = true;
                                    rageActive = true;
                                    if (s.RageAutoFire)
                                    {
                                        int interval = s.RageFireIntervalMs;
                                        if (interval < 20) interval = 20;
                                        int hold = interval / 2;
                                        if (hold < 10) hold = 10;
                                        if (hold > interval) hold = interval;
                                        if (rageHolding && unchecked(now - rageReleaseAt) >= 0)
                                        {
                                            SendLeftButton(false);
                                            rageHolding = false;
                                        }
                                        if (!rageHolding && unchecked(now - rageNextShotAt) >= 0)
                                        {
                                            SendLeftButton(true);
                                            rageHolding = true;
                                            rageReleaseAt = unchecked(now + hold);
                                            rageNextShotAt = unchecked(now + interval);
                                        }
                                        rageFiring = rageHolding;
                                        rageStatus = (rageFiring ? "Ragebot · tir sur " : "Ragebot · verrouillé sur ") + targetName;
                                    }
                                    else
                                    {
                                        rageStatus = "Ragebot · verrouillé sur " + targetName;
                                    }
                                }
                            }
                        }
                    }
                    else if (!view)
                    {
                        stage = StageNoGame;
                    }
                    else if (!s.EspEnabled)
                    {
                        stage = StageEspOff;
                    }
                    else if (!s.EspAimEnabled)
                    {
                        stage = StageAimDisabled;
                    }
                    else if (snap == null)
                    {
                        stage = StageEspWaiting;
                    }
                    else if (snap.Error)
                    {
                        stage = StageEspError;
                    }
                    else if (!snap.Bound)
                    {
                        stage = StageEspWaiting;
                    }
                    else
                    {
                        bool trigger = vk == 0 || KeyDown(vk);
                        if (!trigger)
                        {
                            stage = StageWaiting;
                        }
                        else if (snap.Entities == null || snap.Entities.Count == 0)
                        {
                            stage = StageNoTarget;
                        }
                        else
                        {
                            double aimX, aimY;
                            int pick = FindBestEspTarget(snap.Entities, gx, gy, s.FovRadius, s.AimAtHead, s.WallCheck, out aimX, out aimY);
                            if (pick < 0)
                            {
                                stage = StageNoTarget;
                            }
                            else
                            {
                                EspEntity target = snap.Entities[pick];
                                dx = aimX - gx;
                                dy = aimY - gy;
                                targetName = target.Name ?? "";
                                stage = StageTarget;
                                found = true;
                                MoveMouse(s, dx, dy);
                            }
                        }
                    }
                }
                else if (s.RageEnabled)
                {
                    rageStatus = "Ragebot en pause (" + pauseLabel + ")";
                }

                if (!active || !s.RageEnabled || !s.RageTeleport)
                {
                    ResetRageTeleportState();
                }

                if (!rageActive || !s.RageAutoFire)
                {
                    if (rageHolding)
                    {
                        SendLeftButton(false);
                        rageHolding = false;
                    }
                }

                // Standalone silent aim: own toggle, key, FOV, target point, priority and
                // cadence. Runs whether or not the aimbot is active or enabled at all.
                TickSilentAim(s, snap, view, gx, gy, now, out silentTargetActive, out silentFiring,
                    out silentStatus, out silentTargetName);

                if (!found)
                {
                    fracX = 0.0;
                    fracY = 0.0;
                }

                // Triggerbot runs independently of the aimbot activation key so both can
                // operate together (aim on hold, fire on crosshair overlap).
                bool trigFiring = false;
                string trigStatus;
                if (s.RageEnabled)
                {
                    ReleaseTrigger(ref trigHolding, ref trigTracking, now, s.TriggerCooldownMs, ref trigNextShotAt);
                    trigStatus = "Ragebot actif";
                }
                else if (silentHolding || silentTargetActive)
                {
                    // Silent aim owns the left button while it is locked; its own release
                    // sends the button up, so the trigger must not send a competing up here.
                    if (trigHolding && !silentClickSent) SendLeftButton(false);
                    trigHolding = false;
                    trigTracking = false;
                    trigNextShotAt = unchecked(now + (s.TriggerCooldownMs < 1 ? 1 : s.TriggerCooldownMs));
                    trigStatus = "Silent aim actif";
                }
                else if (!s.TriggerEnabled)
                {
                    ReleaseTrigger(ref trigHolding, ref trigTracking, now, s.TriggerCooldownMs, ref trigNextShotAt);
                    trigStatus = "Trigger désactivé";
                }
                else if (!active)
                {
                    ReleaseTrigger(ref trigHolding, ref trigTracking, now, s.TriggerCooldownMs, ref trigNextShotAt);
                    trigStatus = "Trigger en pause (" + pauseLabel + ")";
                }
                else if (!view)
                {
                    ReleaseTrigger(ref trigHolding, ref trigTracking, now, s.TriggerCooldownMs, ref trigNextShotAt);
                    trigStatus = "Roblox non détecté au premier plan";
                }
                else if (!s.EspEnabled)
                {
                    ReleaseTrigger(ref trigHolding, ref trigTracking, now, s.TriggerCooldownMs, ref trigNextShotAt);
                    trigStatus = "ESP mémoire désactivé";
                }
                else if (snap == null || !snap.Bound || snap.Error)
                {
                    ReleaseTrigger(ref trigHolding, ref trigTracking, now, s.TriggerCooldownMs, ref trigNextShotAt);
                    trigStatus = "ESP mémoire en attente de Roblox…";
                }
                else if (triggerVk != 0 && !KeyDown(triggerVk))
                {
                    ReleaseTrigger(ref trigHolding, ref trigTracking, now, s.TriggerCooldownMs, ref trigNextShotAt);
                    trigStatus = "Trigger prêt · maintiens " + triggerKeyLabel;
                }
                else
                {
                    double tax, tay;
                    int tpick = FindBestTriggerTarget(snap.Entities, gx, gy, s.TriggerFov, s.TriggerAtHead, s.WallCheck, out tax, out tay);
                    if (trigHolding)
                    {
                        if (tpick < 0 || unchecked(now - trigReleaseAt) >= 0)
                        {
                            ReleaseTrigger(ref trigHolding, ref trigTracking, now, s.TriggerCooldownMs, ref trigNextShotAt);
                            trigStatus = "Trigger · relâché";
                        }
                        else
                        {
                            trigFiring = true;
                            trigStatus = "Trigger · tir sur " + (snap.Entities[tpick].Name ?? "");
                        }
                    }
                    else if (tpick < 0)
                    {
                        trigTracking = false;
                        trigStatus = "Trigger prêt · aucune cible dans le FOV";
                    }
                    else if (trigNextShotAt != 0 && unchecked(now - trigNextShotAt) < 0)
                    {
                        trigTracking = false;
                        trigStatus = "Trigger · recharge";
                    }
                    else
                    {
                        EspEntity tent = snap.Entities[tpick];
                        if (!trigTracking)
                        {
                            trigTracking = true;
                            trigAcquiredAt = now;
                        }
                        if (unchecked(now - trigAcquiredAt) < s.TriggerDelayMs)
                        {
                            trigStatus = "Trigger · acquisition " + (tent.Name ?? "");
                        }
                        else
                        {
                            SendLeftButton(true);
                            trigHolding = true;
                            trigReleaseAt = unchecked(now + s.TriggerHoldMs);
                            trigNextShotAt = unchecked(now + s.TriggerHoldMs + s.TriggerCooldownMs);
                            trigFiring = true;
                            trigStatus = "Trigger · tir sur " + (tent.Name ?? "");
                        }
                    }
                }

                tickCount++;
                int elapsed = unchecked(now - rateStart);
                int hz = 0;
                if (elapsed >= 1000)
                {
                    hz = (int)Math.Round(tickCount * 1000.0 / elapsed);
                    tickCount = 0;
                    rateStart = now;
                }

                lock (statsGate)
                {
                    statStage = stage;
                    statTargetVisible = found;
                    statGameForeground = view;
                    statDx = dx;
                    statDy = dy;
                    statTargetName = targetName;
                    statEspAimEnabled = s.EspAimEnabled;
                    statTriggerFiring = trigFiring;
                    statTriggerStatus = trigStatus;
                    statRageActive = rageActive;
                    statRageFiring = rageFiring;
                    statRageStatus = rageStatus ?? "";
                    statShowFovCircle = s.ShowFovCircle;
                    statSilentFiring = silentHolding || silentClickSent;
                    statSilentActive = silentTargetActive;
                    statSilentStatus = silentStatus ?? "";
                    statSilentTargetName = silentTargetName ?? "";
                    // Bullet curve progress is derived from the shot start tick so the HUD
                    // advances the tracer even between engine ticks.
                    int curveElapsed = unchecked(now - curveStartAt);
                    bool curveVisible = curveOn && curveDurationMs > 0 && curveElapsed >= 0 && curveElapsed < curveDurationMs;
                    float curveProg = 0f;
                    if (curveVisible)
                    {
                        curveProg = (float)curveElapsed / curveDurationMs;
                        if (curveProg < 0f) curveProg = 0f;
                        else if (curveProg > 1f) curveProg = 1f;
                    }
                    else if (curveOn && curveElapsed >= curveDurationMs)
                    {
                        curveOn = false;
                    }
                    statCurveActive = curveVisible;
                    statCurveProgress = curveProg;
                    statCurveSx = curveSx;
                    statCurveSy = curveSy;
                    statCurveC1X = curveC1X;
                    statCurveC1Y = curveC1Y;
                    statCurveC2X = curveC2X;
                    statCurveC2Y = curveC2Y;
                    statCurveEx = curveEx;
                    statCurveEy = curveEy;
                    statCurveStyle = curveStyle ?? BulletCurve.StyleArc;
                    statGameName = gameName ?? "";
                    statFov = s.FovRadius;
                    if (view)
                    {
                        statCenterX = gx;
                        statCenterY = gy;
                        statMonLeft = mon.Left;
                        statMonTop = mon.Top;
                        statMonRight = mon.Right;
                        statMonBottom = mon.Bottom;
                    }
                    if (hz > 0) statHz = hz;
                }

                Thread.Sleep(s.LoopDelayMs);
            }

            ReleaseRageFire();
            ReleaseSilentAim();
            FlyController cleanFly = fly;
            if (cleanFly != null) cleanFly.RestoreCameraAim();
            ResetRageTeleportState();
            ReleaseTrigger(ref trigHolding, ref trigTracking, Environment.TickCount, 0, ref trigNextShotAt);

            lock (statsGate)
            {
                statStage = StagePaused;
                statTargetVisible = false;
                statGameForeground = false;
                statTargetName = "";
                statDx = 0;
                statDy = 0;
                statTriggerFiring = false;
                statTriggerStatus = "Trigger arrêté";
                statRageActive = false;
                statRageFiring = false;
                statSilentFiring = false;
                statSilentActive = false;
                statSilentStatus = "Silent aim arrêté";
                statSilentTargetName = "";
                statCurveActive = false;
                statCurveProgress = 0f;
                statRageStatus = "Ragebot arrêté";
            }
        }

        // Standalone silent aim tick. Independent from the aimbot: own enable flag, activation
        // key, FOV, aim point, target priority, wall check and pulse cadence. The camera is
        // pointed at the chosen ESP target for the click window, then restored untouched.
        private void TickSilentAim(Settings s, EspSnapshot snap, bool view, int gx, int gy, int now,
            out bool activeTarget, out bool firing, out string status, out string targetName)
        {
            activeTarget = false;
            firing = false;
            targetName = "";

            if (!s.SilentAim)
            {
                ReleaseSilentAim();
                status = "Silent aim désactivé";
                return;
            }
            if (!active)
            {
                ReleaseSilentAim();
                status = "Silent aim en pause (" + pauseLabel + ")";
                return;
            }
            if (s.RageEnabled)
            {
                // The ragebot already owns the left button while enabled.
                ReleaseSilentAim();
                status = "Silent aim : ragebot actif";
                return;
            }
            if (!view)
            {
                ReleaseSilentAim();
                status = "Silent aim : Roblox non détecté au premier plan";
                return;
            }
            if (!s.EspEnabled)
            {
                ReleaseSilentAim();
                status = "Silent aim : ESP mémoire désactivé";
                return;
            }
            if (snap == null || !snap.Bound || snap.Error)
            {
                ReleaseSilentAim();
                status = snap != null && snap.Error ? "Silent aim : erreur mémoire" : "Silent aim : ESP mémoire en attente";
                return;
            }

            int svk = silentVk;
            string slabel = silentKeyLabel;
            if (svk != 0 && !KeyDown(svk))
            {
                ReleaseSilentAim();
                status = "Silent aim prêt — maintiens " + slabel;
                return;
            }

            bool auto = s.SilentAutoFire;
            if (!auto && !KeyDown(0x01))
            {
                // Manual mode: the user's own left click fires, the camera just aims it.
                ReleaseSilentAim();
                status = "Silent aim prêt — maintiens clic gauche";
                return;
            }

            if (snap.Entities == null || snap.Entities.Count == 0)
            {
                ReleaseSilentAim();
                status = "Silent aim — aucune cible ESP";
                return;
            }

            double ax, ay;
            bool wall = s.WallCheck || s.SilentWallCheck;
            int pick = FindBestRageTarget(snap.Entities, gx, gy, s.SilentFov, s.SilentAtHead, wall,
                s.SilentPriority, out ax, out ay);
            if (pick < 0)
            {
                ReleaseSilentAim();
                status = "Silent aim — aucune cible dans le FOV";
                return;
            }

            EspEntity t = snap.Entities[pick];
            targetName = t.Name ?? "";
            activeTarget = true;

            FlyController fc = fly;
            if (fc == null || !t.HasWorldPos)
            {
                ReleaseSilentAim();
                status = fc == null ? "Silent aim — caméra indisponible" : "Silent aim — position monde indisponible";
                return;
            }

            int hold = s.SilentHoldMs;
            if (hold < 5) hold = 5; else if (hold > 500) hold = 500;
            int cooldown = s.SilentCooldownMs;
            if (cooldown < 10) cooldown = 10; else if (cooldown > 2000) cooldown = 2000;

            bool needSpoof = !auto || silentHolding || unchecked(now - silentNextShotAt) >= 0;
            bool shotStarted = false;
            if (needSpoof)
            {
                float aimWorldY = t.WorldY + (s.SilentAtHead ? RageTpHeadY : RageTpTorsoY);
                if (!fc.SpoofCameraAim(t.WorldX, aimWorldY, t.WorldZ))
                {
                    ReleaseSilentAim();
                    status = "Silent aim — caméra indisponible";
                    return;
                }
                if (!silentHolding)
                {
                    silentHolding = true;
                    if (auto)
                    {
                        SendLeftButton(true);
                        silentClickSent = true;
                        silentReleaseAt = unchecked(now + hold);
                        silentNextShotAt = unchecked(now + hold + cooldown);
                    }
                    shotStarted = true;
                }
            }

            if (shotStarted) StartBulletCurve(s, gx, gy, ax, ay, now);

            if (auto && silentHolding && unchecked(now - silentReleaseAt) >= 0)
            {
                // Hold window elapsed: button up, camera restored until the next shot.
                ReleaseSilentAim();
            }

            firing = auto ? silentHolding : true;
            if (auto)
            {
                status = (silentHolding ? "Silent aim — tir sur " : "Silent aim — verrouillé sur ") + targetName;
            }
            else
            {
                status = "Silent aim — tir manuel sur " + targetName;
            }
        }

        private void ReleaseSilentAim()
        {
            if (silentClickSent)
            {
                SendLeftButton(false);
                silentClickSent = false;
            }
            if (silentHolding)
            {
                silentHolding = false;
                FlyController fc = fly;
                if (fc != null) fc.RestoreCameraAim();
            }
        }

        // Starts the tracer for one shot: cubic Bezier from the weapon anchor to the screen
        // aim point, shaped by the configured style and bend. Pure display geometry tied to
        // the click that was just sent, so it works with the aimbot completely off.
        private void StartBulletCurve(Settings s, int gx, int gy, double aimX, double aimY, int now)
        {
            curveOn = false;
            if (!s.CurveEnabled) return;
            float ex = (float)aimX;
            float ey = (float)aimY;
            if (!MemoryEsp.IsFinite(ex) || !MemoryEsp.IsFinite(ey)) return;
            int bend = s.CurveBend;
            if (bend < 0) bend = 0; else if (bend > 100) bend = 100;
            int speed = s.CurveSpeedMs;
            if (speed < 60) speed = 60; else if (speed > 800) speed = 800;
            string style = Settings.NormalizeCurveStyle(s.CurveStyle);
            float sx, sy, c1x, c1y, c2x, c2y;
            BulletCurve.WeaponAnchor(gx, gy, out sx, out sy);
            BulletCurve.Build(style, sx, sy, ex, ey, bend, out c1x, out c1y, out c2x, out c2y);
            curveSx = sx; curveSy = sy;
            curveC1X = c1x; curveC1Y = c1y;
            curveC2X = c2x; curveC2Y = c2y;
            curveEx = ex; curveEy = ey;
            curveStyle = style;
            curveDurationMs = speed;
            curveStartAt = now;
            curveOn = true;
        }

        private static bool TryGetGameView(bool requireRoblox, out IntPtr hwnd, out int cx, out int cy, out NativeMethods.RECT monitor, out string gameName)
        {
            hwnd = NativeMethods.GetForegroundWindow();
            cx = 0; cy = 0;
            monitor = new NativeMethods.RECT();
            gameName = "";
            if (hwnd == IntPtr.Zero) return false;

            uint pid;
            NativeMethods.GetWindowThreadProcessId(hwnd, out pid);
            if (pid == 0) return false;

            string pname;
            try
            {
                using (Process p = Process.GetProcessById((int)pid))
                {
                    pname = p.ProcessName;
                }
            }
            catch
            {
                return false;
            }

            if (requireRoblox && !pname.StartsWith("Roblox", StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }
            gameName = pname;

            NativeMethods.RECT rc;
            if (!NativeMethods.GetClientRect(hwnd, out rc)) return false;
            if (rc.Right - rc.Left < 320 || rc.Bottom - rc.Top < 240) return false;

            NativeMethods.POINT origin = new NativeMethods.POINT();
            origin.X = 0;
            origin.Y = 0;
            if (!NativeMethods.ClientToScreen(hwnd, ref origin)) return false;

            cx = origin.X + (rc.Right - rc.Left) / 2;
            cy = origin.Y + (rc.Bottom - rc.Top) / 2;

            IntPtr hmon = NativeMethods.MonitorFromWindow(hwnd, NativeMethods.MONITOR_DEFAULTTONEAREST);
            if (hmon == IntPtr.Zero) return false;
            NativeMethods.MONITORINFO mi = new NativeMethods.MONITORINFO();
            mi.cbSize = Marshal.SizeOf(typeof(NativeMethods.MONITORINFO));
            if (!NativeMethods.GetMonitorInfo(hmon, ref mi)) return false;
            monitor = mi.rcMonitor;
            return true;
        }

        // Fractional accumulator: the smoothed step is accumulated so the mouse still converges at
        // sub-pixel distances, and each tick is clamped to MaxStep.
        private void MoveMouse(Settings s, double dx, double dy)
        {
            double smooth = s.Smoothing;
            if (smooth < 1.0) smooth = 1.0;
            double wantX = Math.Abs(dx) < 0.5 ? 0.0 : dx / smooth;
            double wantY = Math.Abs(dy) < 0.5 ? 0.0 : dy / smooth;
            fracX += wantX;
            fracY += wantY;

            int moveX = (int)(fracX >= 0.0 ? Math.Floor(fracX) : Math.Ceiling(fracX));
            int moveY = (int)(fracY >= 0.0 ? Math.Floor(fracY) : Math.Ceiling(fracY));
            int max = s.MaxStep;
            if (moveX > max) moveX = max; else if (moveX < -max) moveX = -max;
            if (moveY > max) moveY = max; else if (moveY < -max) moveY = -max;
            fracX -= moveX;
            fracY -= moveY;
            if (Math.Abs(fracX) > 4.0) fracX = 0.0;
            if (Math.Abs(fracY) > 4.0) fracY = 0.0;
            if (moveX == 0 && moveY == 0) return;

            NativeMethods.INPUT[] inputs = new NativeMethods.INPUT[1];
            inputs[0].type = 0;
            inputs[0].mi.dx = moveX;
            inputs[0].mi.dy = moveY;
            inputs[0].mi.mouseData = 0;
            inputs[0].mi.dwFlags = NativeMethods.MOUSEEVENTF_MOVE;
            inputs[0].mi.time = 0;
            inputs[0].mi.dwExtraInfo = IntPtr.Zero;
            NativeMethods.SendInput(1, inputs, Marshal.SizeOf(typeof(NativeMethods.INPUT)));
        }

        // Rage snap: land the aim point in one SendInput, no smoothing and no max-step clamp.
        private void MoveMouseSnap(double dx, double dy)
        {
            int moveX = (int)Math.Round(dx);
            int moveY = (int)Math.Round(dy);
            if (moveX == 0 && moveY == 0) return;

            NativeMethods.INPUT[] inputs = new NativeMethods.INPUT[1];
            inputs[0].type = 0;
            inputs[0].mi.dx = moveX;
            inputs[0].mi.dy = moveY;
            inputs[0].mi.mouseData = 0;
            inputs[0].mi.dwFlags = NativeMethods.MOUSEEVENTF_MOVE;
            inputs[0].mi.time = 0;
            inputs[0].mi.dwExtraInfo = IntPtr.Zero;
            NativeMethods.SendInput(1, inputs, Marshal.SizeOf(typeof(NativeMethods.INPUT)));
        }

        public static int ResolveActivation(string raw, out string label)
        {
            string a = (raw ?? "").Trim().ToUpperInvariant();
            if (a == "ALWAYS")
            {
                label = "toujours actif";
                return 0;
            }
            KeyDef def;
            if (KeyNames.TryResolve(a, out def))
            {
                label = def.Label;
                return def.Vk;
            }
            label = "RMB (defaut)";
            return 0x02;
        }
    }
}
