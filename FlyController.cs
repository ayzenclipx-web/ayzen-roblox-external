using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;

namespace RobloxExternalAimbot
{
    internal sealed class FlyStats
    {
        public bool Bound;
        public bool Active;
        public string Status = "Fly en attente de Roblox";
        public float X;
        public float Y;
        public float Z;
        public int Hz;
    }

    // External fly: drives the local character's HumanoidRootPart through the game's own
    // Primitive transform (CFrame copies at PrimitiveRotation and PrimitiveRotationAlt).
    // The character position is integrated locally from the configured movement keys
    // (AZERTY ZQSD/Space/Ctrl by default) and the camera basis, then written at high
    // frequency so gravity and replicate never get a say. Linear/angular velocity are zeroed
    // in the same write so the physics step cannot pull the part back between ticks.
    internal sealed class FlyController : IDisposable
    {
        private const uint PROCESS_VM_READ = 0x0010;
        private const uint PROCESS_VM_WRITE = 0x0020;
        private const uint PROCESS_VM_OPERATION = 0x0008;
        private const uint PROCESS_QUERY_INFORMATION = 0x0400;
        private const uint PROCESS_ACCESS = PROCESS_VM_READ | PROCESS_VM_WRITE | PROCESS_VM_OPERATION | PROCESS_QUERY_INFORMATION;
        private const uint STILL_ACTIVE = 259;

        private const int LoopSleepActiveMs = 1;
        private const int LoopSleepIdleMs = 2;
        private const int ProcessCheckMs = 500;
        private const int OffsetsCheckMs = 1000;
        private const int BindRefreshMs = 500;
        private const int StructureRefreshMs = 2000;
        private const int ResolveRetryMs = 100;
        private const int ActiveStatusRefreshMs = 100;
        private const int TeleportNoticeMs = 1600;
        private const float MinRageTeleportDistance = 1.5f;
        private const float MaxRageTeleportDistance = 10.0f;
        private const int MaxWriteFailures = 3;
        private const double MaxFrameDt = 0.05;
        private const long MaxCoord = 1000000L;
        private const int MaxChildBytes = 16 * 4096;
        private const int StdStringScratchBytes = 256;

        private readonly string offsetsPath;
        private readonly string processName;
        private readonly object gate = new object();
        private readonly object rageTeleportGate = new object();
        private RageTeleportRequest pendingRageTeleport;
        private int rageTeleportSeq;
        private int rageTeleportAppliedSeq;
        private bool rageTeleportLastOk;
        private Thread thread;
        private volatile bool running;
        private volatile bool masterActive = true;
        private volatile bool flightOn;
        private volatile bool pendingTeleport;
        private volatile FlyRuntime runtime = new FlyRuntime(new Settings());
        private readonly Settings fallbackSettings = new Settings();
        private bool timerRaised;

        // Immutable settings + resolved virtual keys so the worker never sees a half-applied keybind.
        private sealed class FlyRuntime
        {
            public readonly Settings Settings;
            public readonly int ToggleVk;
            public readonly int StopVk;
            public readonly int ForwardVk;
            public readonly int BackVk;
            public readonly int LeftVk;
            public readonly int RightVk;
            public readonly int UpVk;
            public readonly int DownVk;
            public readonly int TeleportVk;
            public readonly string ToggleLabel;
            public readonly string IdleStatus;

            public FlyRuntime(Settings s)
            {
                Settings = s.Clone();
                ToggleVk = KeyNames.ResolveVk(Settings.FlyToggleKey, "F2");
                StopVk = KeyNames.ResolveVk(Settings.FlyStopKey, "ESC");
                ForwardVk = KeyNames.ResolveVk(Settings.FlyForwardKey, "Z");
                BackVk = KeyNames.ResolveVk(Settings.FlyBackKey, "S");
                LeftVk = KeyNames.ResolveVk(Settings.FlyLeftKey, "Q");
                RightVk = KeyNames.ResolveVk(Settings.FlyRightKey, "D");
                UpVk = KeyNames.ResolveVk(Settings.FlyUpKey, "SPACE");
                DownVk = KeyNames.ResolveVk(Settings.FlyDownKey, "CTRL");
                TeleportVk = KeyNames.ResolveVk(Settings.TeleportKey, "F3");
                ToggleLabel = Lang.T(KeyNames.LabelOf(Settings.FlyToggleKey, "F2"));
                IdleStatus = Lang.F("Vol en attente · {0} pour voler", ToggleLabel);
            }
        }

        // One-shot teleport requested by the ragebot worker. The fly worker applies it on its own
        // thread so every character write stays on the thread that owns the process handle.
        private sealed class RageTeleportRequest
        {
            public int Seq;
            public float TargetX, TargetY, TargetZ;
            public bool HasFacing;
            public float ForwardX, ForwardZ;
            public float Distance;
        }

        // Worker state.
        private EspOffsets offsets;
        private DateTime offsetsStamp;
        private IntPtr processHandle = IntPtr.Zero;
        private int pid;
        private long moduleBase;
        private int nextProcessCheckAt;
        private int nextProcessScanAt;
        private int nextOffsetsCheckAt;
        private string lastAccessError = "";

        private long boundPlayers;
        private long boundLocalPlayer;
        private long boundWorkspace;
        private long boundCamera;
        private long boundModel;
        private long humanoid;
        private long rootPart;
        private long rootPrim;
        private int nextBindAt;
        private int nextResolveAt;
        private int nextCameraBindAt;
        private string lastCharacterError = "";
        private int writeFailures;

        private bool hasVirtual;
        private float vx, vy, vz;
        private float lastYawX = 0f;
        private float lastYawZ = -1f;

        private readonly byte[] buf4 = new byte[4];
        private readonly byte[] buf8 = new byte[8];
        private readonly byte[] buf12 = new byte[12];
        private readonly byte[] buf32 = new byte[32];
        private readonly byte[] camBuf = new byte[36];
        private readonly byte[] writeBuf = new byte[128];
        private readonly byte[] childrenRaw = new byte[MaxChildBytes];
        private readonly byte[] stdScratch = new byte[StdStringScratchBytes];
        private readonly List<long> childScratch = new List<long>(64);
        private readonly List<long> playerScratch = new List<long>(64);
        private readonly List<TeleportCandidate> candidateScratch = new List<TeleportCandidate>(32);
        private readonly Random rng = new Random();
        private readonly float[] yawFloats = new float[9];
        private readonly float[] posFloats = new float[3];

        private struct TeleportCandidate
        {
            public float X, Y, Z;
            public long TeamPtr;
            public int TeamColor;
            public string Name;
        }

        private string activeStatus;
        private int nextActiveStatusAt;
        private string teleportNotice;
        private int teleportNoticeUntil;

        // Stats under gate.
        private bool statBound;
        private bool statActive;
        private string statStatus = "Fly en attente de Roblox";
        private float statX, statY, statZ;
        private int statHz;

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern IntPtr OpenProcess(uint access, bool inherit, int pid);
        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool CloseHandle(IntPtr h);
        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool GetExitCodeProcess(IntPtr h, out uint exitCode);
        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool ReadProcessMemory(IntPtr h, IntPtr addr, byte[] buf, int size, out IntPtr read);
        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool WriteProcessMemory(IntPtr h, IntPtr addr, byte[] buf, int size, out IntPtr written);

        public FlyController(string offsetsPath) : this(offsetsPath, "RobloxPlayerBeta")
        {
        }

        internal FlyController(string offsetsPath, string processName)
        {
            this.offsetsPath = offsetsPath;
            this.processName = string.IsNullOrEmpty(processName) ? "RobloxPlayerBeta" : processName;
            offsets = EspOffsets.Load(offsetsPath);
            offsetsStamp = ReadStamp(offsetsPath);
        }

        public void ApplySettings(Settings s)
        {
            if (s == null) return;
            runtime = new FlyRuntime(s);
        }

        public void SetMasterActive(bool on)
        {
            masterActive = on;
            if (!on)
            {
                flightOn = false;
                pendingTeleport = false;
                ResetVirtual();
                lock (rageTeleportGate) { pendingRageTeleport = null; }
            }
        }

        // Queues a placement behind the target. Returns the request sequence the caller polls
        // through RageTeleportAppliedSeq; the latest request always overwrites any pending one.
        public int RequestRageTeleport(float targetX, float targetY, float targetZ,
            bool hasFacing, float forwardX, float forwardZ, float distance)
        {
            lock (rageTeleportGate)
            {
                rageTeleportSeq++;
                RageTeleportRequest r = new RageTeleportRequest();
                r.Seq = rageTeleportSeq;
                r.TargetX = targetX;
                r.TargetY = targetY;
                r.TargetZ = targetZ;
                r.HasFacing = hasFacing;
                r.ForwardX = forwardX;
                r.ForwardZ = forwardZ;
                r.Distance = distance;
                pendingRageTeleport = r;
                return r.Seq;
            }
        }

        public int RageTeleportAppliedSeq()
        {
            lock (rageTeleportGate) { return rageTeleportAppliedSeq; }
        }

        public bool RageTeleportLastOk()
        {
            lock (rageTeleportGate) { return rageTeleportLastOk; }
        }

        // Silent aim camera spoof: temporarily replaces the game's Camera rotation with a basis
        // looking straight at the target, so a click fired during the hold hits it while the
        // user's real mouse never moves. The original 36 bytes are restored right after the
        // click window; only one spoof can be active at a time.
        public bool SpoofCameraAim(float targetX, float targetY, float targetZ)
        {
            lock (silentGate)
            {
                IntPtr h = processHandle;
                long cam = boundCamera;
                if (h == IntPtr.Zero || cam == 0) return false;
                long rotAddr = cam + offsets.CameraRotation;
                long posAddr = cam + offsets.CameraPosition;
                IntPtr read;
                if (!ReadProcessMemory(h, new IntPtr(posAddr), silentPosBuf, 12, out read) || read.ToInt64() != 12) return false;
                float cx = BitConverter.ToSingle(silentPosBuf, 0);
                float cy = BitConverter.ToSingle(silentPosBuf, 4);
                float cz = BitConverter.ToSingle(silentPosBuf, 8);
                float lx = targetX - cx;
                float ly = targetY - cy;
                float lz = targetZ - cz;
                float len = (float)Math.Sqrt(lx * lx + ly * ly + lz * lz);
                if (!MemoryEsp.IsFinite(lx) || !MemoryEsp.IsFinite(ly) || !MemoryEsp.IsFinite(lz) || !(len > 0.001f)) return false;
                lx /= len; ly /= len; lz /= len;
                // right = normalize(worldUp x back), back = -look
                float rx = -lz, rz = lx;
                float rlen = (float)Math.Sqrt(rx * rx + rz * rz);
                if (rlen < 1e-4f) { rx = 1f; rz = 0f; }
                else { rx /= rlen; rz /= rlen; }
                // up = back x right
                float ux = -ly * rz;
                float uy = lx * rz - lz * rx;
                float uz = ly * rx;
                // Row-major 3x3: columns right(0,3,6), up(1,4,7), back(2,5,8).
                silentMat[0] = rx; silentMat[1] = ux; silentMat[2] = -lx;
                silentMat[3] = 0f; silentMat[4] = uy; silentMat[5] = -ly;
                silentMat[6] = rz; silentMat[7] = uz; silentMat[8] = -lz;
                Buffer.BlockCopy(silentMat, 0, silentBuf, 0, 36);
                if (!silentSpoofed || silentAddr != rotAddr)
                {
                    // A camera pointer that moved means the old buffer belongs to another
                    // instance: drop it instead of restoring stale bytes over the new one.
                    silentSpoofed = false;
                    IntPtr origRead;
                    if (!ReadProcessMemory(h, new IntPtr(rotAddr), silentOrig, 36, out origRead) || origRead.ToInt64() != 36) return false;
                    silentAddr = rotAddr;
                }
                IntPtr written;
                if (!WriteProcessMemory(h, new IntPtr(rotAddr), silentBuf, 36, out written) || written.ToInt64() != 36) return false;
                silentSpoofed = true;
                return true;
            }
        }

        public void RestoreCameraAim()
        {
            lock (silentGate)
            {
                if (!silentSpoofed) return;
                IntPtr h = processHandle;
                if (h != IntPtr.Zero && silentAddr != 0)
                {
                    IntPtr written;
                    WriteProcessMemory(h, new IntPtr(silentAddr), silentOrig, 36, out written);
                }
                silentSpoofed = false;
                silentAddr = 0;
            }
        }

        public void Start()
        {
            if (thread != null) return;
            running = true;
            uint timerRes = NativeMethods.timeBeginPeriod(1);
            timerRaised = timerRes == 0;
            Thread t = new Thread(Loop);
            t.IsBackground = true;
            t.Name = "fly-control";
            thread = t;
            t.Start();
        }

        public void Stop()
        {
            running = false;
            flightOn = false;
            Thread t = thread;
            if (t != null)
            {
                t.Join(1500);
                thread = null;
            }
            if (timerRaised)
            {
                NativeMethods.timeEndPeriod(1);
                timerRaised = false;
            }
            RestoreCameraAim();
            CloseProcess();
        }

        public void Dispose()
        {
            Stop();
        }

        public FlyStats GetStats()
        {
            FlyStats st = new FlyStats();
            lock (gate)
            {
                st.Bound = statBound;
                st.Active = statActive;
                st.Status = statStatus;
                st.X = statX;
                st.Y = statY;
                st.Z = statZ;
                st.Hz = statHz;
            }
            return st;
        }

        private static bool KeyDown(int vk)
        {
            return (NativeMethods.GetAsyncKeyState(vk) & 0x8000) != 0;
        }

        private static DateTime ReadStamp(string path)
        {
            try { return File.Exists(path) ? File.GetLastWriteTimeUtc(path) : DateTime.MinValue; }
            catch { return DateTime.MinValue; }
        }

        private void ReloadOffsetsIfChanged()
        {
            DateTime stamp = ReadStamp(offsetsPath);
            if (stamp == offsetsStamp) return;
            offsetsStamp = stamp;
            offsets = EspOffsets.Load(offsetsPath);
            InvalidateBinding();
        }

        private void Loop()
        {
            bool toggleWas = false;
            bool stopWas = false;
            bool teleportWas = false;
            int frames = 0;
            int rateStart = Environment.TickCount;
            int hz = 0;
            Stopwatch clock = Stopwatch.StartNew();

            while (running)
            {
                FlyRuntime rt = runtime;
                Settings s = rt != null ? rt.Settings : fallbackSettings;
                int now = Environment.TickCount;
                double dtSeconds = clock.Elapsed.TotalSeconds;
                clock.Restart();
                if (dtSeconds <= 0.0) dtSeconds = 0.001;
                else if (dtSeconds > MaxFrameDt) dtSeconds = MaxFrameDt;

                bool toggleDown = rt != null && rt.ToggleVk != 0 && KeyDown(rt.ToggleVk);
                if (toggleDown && !toggleWas && s.FlyEnabled && masterActive)
                {
                    flightOn = !flightOn;
                    ResetVirtual();
                }
                toggleWas = toggleDown;

                bool stopDown = rt != null && rt.StopVk != 0 && KeyDown(rt.StopVk);
                if (stopDown && !stopWas && flightOn)
                {
                    flightOn = false;
                    ResetVirtual();
                }
                stopWas = stopDown;

                bool teleportDown = rt != null && rt.TeleportVk != 0 && KeyDown(rt.TeleportVk);
                if (teleportDown && !teleportWas && masterActive) pendingTeleport = true;
                teleportWas = teleportDown;

                if (!masterActive || !s.FlyEnabled)
                {
                    flightOn = false;
                    ResetVirtual();
                }

                bool active = false;
                try
                {
                    active = Tick(s, rt, now, dtSeconds, hz);
                }
                catch (Exception ex)
                {
                    activeStatus = null;
                    Publish(false, false, Lang.F("Erreur fly : {0}", ex.Message), hz);
                }

                frames++;
                int elapsed = unchecked(now - rateStart);
                if (elapsed >= 1000)
                {
                    hz = (int)Math.Round(frames * 1000.0 / elapsed);
                    frames = 0;
                    rateStart = now;
                }
                Thread.Sleep(active ? LoopSleepActiveMs : LoopSleepIdleMs);
            }
            CloseProcess();
        }

        private bool Tick(Settings s, FlyRuntime rt, int now, double dtSeconds, int hz)
        {
            if (unchecked(now - nextOffsetsCheckAt) >= 0)
            {
                nextOffsetsCheckAt = unchecked(now + OffsetsCheckMs);
                ReloadOffsetsIfChanged();
            }
            EspOffsets off = offsets;

            bool wantTeleport = pendingTeleport;
            pendingTeleport = false;

            RageTeleportRequest rageReq = null;
            lock (rageTeleportGate)
            {
                if (pendingRageTeleport != null)
                {
                    rageReq = pendingRageTeleport;
                    pendingRageTeleport = null;
                }
            }

            if (!EnsureProcess(now))
            {
                CompleteRageTeleport(rageReq, false);
                ResetVirtual();
                string status = lastAccessError.Length > 0 ? lastAccessError : "Roblox introuvable — lance le jeu";
                Publish(false, false, status, hz);
                return false;
            }

            // Silent aim needs the camera pointer even when fly and teleport are idle.
            EnsureCameraBinding(off, now);

            if (rageReq != null) ExecuteRageTeleportRequest(off, rageReq, now);

            if (wantTeleport)
            {
                if (!IsForegroundRoblox())
                {
                    SetTeleportNotice("Roblox au premier plan requis", now);
                }
                else if (!EnsureCharacter(off, now))
                {
                    SetTeleportNotice(lastCharacterError.Length > 0 ? lastCharacterError : "Personnage introuvable — entre en partie", now);
                }
                else if (!LocalCharacterAlive(off))
                {
                    SetTeleportNotice("Personnage mort · téléportation impossible", now);
                }
                else
                {
                    ExecuteTeleport(off, now);
                }
            }

            if (!s.FlyEnabled)
            {
                ResetVirtual();
                Publish(false, false, "Fly désactivé", hz);
                return false;
            }

            if (!flightOn)
            {
                string idle = rt != null ? rt.IdleStatus : "Vol en attente de Roblox";
                Publish(false, boundPlayers != 0 && ReadU64(boundPlayers + off.PlayersLocalPlayer) != 0, idle, hz);
                return false;
            }

            if (!IsForegroundRoblox())
            {
                ResetVirtual();
                Publish(false, true, "Roblox au premier plan requis", hz);
                return false;
            }

            if (!EnsureCharacter(off, now))
            {
                ResetVirtual();
                Publish(false, false, lastCharacterError.Length > 0 ? lastCharacterError : "Personnage introuvable — entre en partie", hz);
                return false;
            }
            if (humanoid != 0)
            {
                float hp = ReadF32(humanoid + off.HumanoidHealth);
                if (!(hp > 0f) || float.IsNaN(hp) || float.IsInfinity(hp))
                {
                    ResetVirtual();
                    Publish(false, true, "Personnage mort · en attente de réapparition", hz);
                    return false;
                }
            }

            // Camera basis: memory holds the 3x3 rotation as rows of [right, up, back].
            float camX, camY, camZ;
            if (!ReadCameraBasis(out camX, out camY, out camZ))
            {
                Publish(false, true, "Caméra indisponible", hz);
                return false;
            }
            float lookX = -camX, lookY = -camY, lookZ = -camZ;

            if (!hasVirtual)
            {
                float px, py, pz;
                if (!ReadVec3(rootPrim + off.PrimitivePosition, out px, out py, out pz) || !ValidPos(px, py, pz))
                {
                    InvalidateCharacter();
                    Publish(false, true, "Position du personnage illisible", hz);
                    return false;
                }
                vx = px;
                vy = py;
                vz = pz;
                hasVirtual = true;
                nextActiveStatusAt = 0;
            }

            int fwd = rt != null ? (KeyDown(rt.ForwardVk) ? 1 : 0) - (KeyDown(rt.BackVk) ? 1 : 0) : 0;
            int strafe = rt != null ? (KeyDown(rt.RightVk) ? 1 : 0) - (KeyDown(rt.LeftVk) ? 1 : 0) : 0;
            int vert = rt != null ? (KeyDown(rt.UpVk) ? 1 : 0) - (KeyDown(rt.DownVk) ? 1 : 0) : 0;
            float moveX = 0f, moveY = 0f, moveZ = 0f;
            if (fwd != 0)
            {
                moveX += lookX * fwd;
                moveY += lookY * fwd;
                moveZ += lookZ * fwd;
            }
            if (strafe != 0)
            {
                moveX += camRightX * strafe;
                moveZ += camRightZ * strafe;
            }
            if (vert != 0) moveY += vert;

            float len = (float)Math.Sqrt(moveX * moveX + moveY * moveY + moveZ * moveZ);
            if (len > 0.0001f)
            {
                float speed = (float)s.FlySpeed;
                if (speed < 10f) speed = 10f;
                if (speed > 500f) speed = 500f;
                float dist = speed * (float)dtSeconds / len;
                vx += moveX * dist;
                vy += moveY * dist;
                vz += moveZ * dist;
            }
            if (!ValidPos(vx, vy, vz))
            {
                ResetVirtual();
                Publish(false, true, "Position hors limites — vol réinitialisé", hz);
                return false;
            }

            // Yaw-only rotation facing the camera's horizontal look direction.
            float lx = lookX, lz = lookZ;
            float hl = (float)Math.Sqrt(lx * lx + lz * lz);
            if (hl < 0.01f)
            {
                lx = lastYawX;
                lz = lastYawZ;
            }
            else
            {
                lx /= hl;
                lz /= hl;
                lastYawX = lx;
                lastYawZ = lz;
            }
            float rx = -lz;
            float rz = lx;
            yawFloats[0] = rx; yawFloats[1] = 0f; yawFloats[2] = -lx;
            yawFloats[3] = 0f; yawFloats[4] = 1f; yawFloats[5] = 0f;
            yawFloats[6] = rz; yawFloats[7] = 0f; yawFloats[8] = -lz;
            posFloats[0] = vx; posFloats[1] = vy; posFloats[2] = vz;

            if (!WriteTransform(off, yawFloats, posFloats))
            {
                writeFailures++;
                if (writeFailures >= MaxWriteFailures)
                {
                    writeFailures = 0;
                    InvalidateCharacter();
                    Publish(false, false, "Écriture mémoire refusée — personnage réinitialisé", hz);
                }
                else
                {
                    Publish(false, true, "Écriture mémoire refusée — nouvelle tentative", hz);
                }
                return false;
            }
            writeFailures = 0;

            if (activeStatus == null || unchecked(now - nextActiveStatusAt) >= 0)
            {
                nextActiveStatusAt = unchecked(now + ActiveStatusRefreshMs);
                activeStatus = Lang.F("Vol actif · {0:0} studs/s  ·  X {1:0}  Y {2:0}  Z {3:0}",
                    s.FlySpeed, vx, vy, vz);
            }
            Publish(true, true, activeStatus, hz);
            return true;
        }

        private bool LocalCharacterAlive(EspOffsets off)
        {
            if (humanoid == 0) return true;
            float hp = ReadF32(humanoid + off.HumanoidHealth);
            return (hp > 0f) && !float.IsNaN(hp) && !float.IsInfinity(hp);
        }

        private void SetTeleportNotice(string text, int now)
        {
            teleportNotice = string.IsNullOrEmpty(text) ? "Téléportation" : text;
            teleportNoticeUntil = unchecked(now + TeleportNoticeMs);
        }

        private void CompleteRageTeleport(RageTeleportRequest req, bool ok)
        {
            if (req == null) return;
            lock (rageTeleportGate)
            {
                if (req.Seq > rageTeleportAppliedSeq)
                {
                    rageTeleportAppliedSeq = req.Seq;
                    rageTeleportLastOk = ok;
                }
            }
        }

        // Places the local HumanoidRootPart behind the locked target and aims it the same way
        // the target faces. Without a valid target facing, falls back to the line from the
        // target to the current local position, keeping the local character facing the target.
        private void ExecuteRageTeleportRequest(EspOffsets off, RageTeleportRequest req, int now)
        {
            bool ok = false;
            if (EnsureCharacter(off, now) && LocalCharacterAlive(off))
            {
                float dist = req.Distance;
                if (dist < MinRageTeleportDistance) dist = MinRageTeleportDistance;
                if (dist > MaxRageTeleportDistance) dist = MaxRageTeleportDistance;

                float tx = req.TargetX, ty = req.TargetY, tz = req.TargetZ;
                float fx, fz, bx, by, bz;
                bool haveDir = false;
                if (req.HasFacing)
                {
                    fx = req.ForwardX;
                    fz = req.ForwardZ;
                    float fl = (float)Math.Sqrt(fx * fx + fz * fz);
                    if (fl > 0.01f && MemoryEsp.IsFinite(fl))
                    {
                        fx /= fl;
                        fz /= fl;
                        haveDir = true;
                    }
                }
                else
                {
                    fx = 0f;
                    fz = 0f;
                }

                if (haveDir)
                {
                    bx = tx - fx * dist;
                    by = ty;
                    bz = tz - fz * dist;
                }
                else
                {
                    float lx, ly, lz;
                    if (rootPrim != 0 && ReadVec3(rootPrim + off.PrimitivePosition, out lx, out ly, out lz) &&
                        ValidPos(lx, ly, lz))
                    {
                        float dx = lx - tx, dz = lz - tz;
                        float dl = (float)Math.Sqrt(dx * dx + dz * dz);
                        if (dl < 0.01f)
                        {
                            dx = 0f;
                            dz = 1f;
                            dl = 1f;
                        }
                        dx /= dl;
                        dz /= dl;
                        bx = tx + dx * dist;
                        bz = tz + dz * dist;
                        by = ty;
                        fx = -dx;
                        fz = -dz;
                    }
                    else
                    {
                        fx = 0f;
                        fz = -1f;
                        bx = tx;
                        by = ty;
                        bz = tz - dist;
                    }
                }

                if (ValidPos(bx, by, bz))
                {
                    float rx = -fz;
                    float rz = fx;
                    yawFloats[0] = rx; yawFloats[1] = 0f; yawFloats[2] = -fx;
                    yawFloats[3] = 0f; yawFloats[4] = 1f; yawFloats[5] = 0f;
                    yawFloats[6] = rz; yawFloats[7] = 0f; yawFloats[8] = -fz;
                    posFloats[0] = bx; posFloats[1] = by; posFloats[2] = bz;
                    if (WriteTransform(off, yawFloats, posFloats))
                    {
                        vx = bx;
                        vy = by;
                        vz = bz;
                        hasVirtual = true;
                        activeStatus = null;
                        nextActiveStatusAt = 0;
                        writeFailures = 0;
                        ok = true;
                    }
                }
            }
            CompleteRageTeleport(req, ok);
        }

        // Picks a random other living player (never the local player and never a teammate
        // when team data is reliable), then jumps the local HumanoidRootPart onto them and
        // zeroes both velocity vectors in the same write so physics cannot drag the part back.
        private void ExecuteTeleport(EspOffsets off, int now)
        {
            string savedError = lastCharacterError;
            int count = FillChildren(boundPlayers, off);
            playerScratch.Clear();
            for (int i = 0; i < count; i++)
            {
                long p = childScratch[i];
                if (p == boundLocalPlayer) continue;
                if (ClassEquals(p, "Player", off)) playerScratch.Add(p);
            }

            candidateScratch.Clear();
            for (int i = 0; i < playerScratch.Count; i++)
            {
                long p = playerScratch[i];
                long model = ReadU64(p + off.PlayerModelInstance);
                if (model == 0) continue;
                long hum, part, prim;
                if (!TryResolveCharacter(model, off, out hum, out part, out prim)) continue;
                if (hum == 0) continue;
                float hp = ReadF32(hum + off.HumanoidHealth);
                if (!(hp > 0f) || float.IsNaN(hp) || float.IsInfinity(hp)) continue;
                float x, y, z;
                if (!ReadVec3(prim + off.PrimitivePosition, out x, out y, out z)) continue;
                if (!ValidPos(x, y, z)) continue;

                TeleportCandidate c = new TeleportCandidate();
                c.X = x;
                c.Y = y;
                c.Z = z;
                c.TeamPtr = off.PlayerTeam != 0 ? ReadU64(p + off.PlayerTeam) : 0;
                c.TeamColor = ReadI32(p + off.PlayerTeamColor);
                c.Name = ReadPlayerName(p, off);
                candidateScratch.Add(c);
            }
            lastCharacterError = savedError;

            if (candidateScratch.Count == 0)
            {
                SetTeleportNotice("Aucun autre joueur à téléporter", now);
                return;
            }

            long myTeamPtr = off.PlayerTeam != 0 ? ReadU64(boundLocalPlayer + off.PlayerTeam) : 0;
            int myColor = ReadI32(boundLocalPlayer + off.PlayerTeamColor);
            bool colorTeams = false;
            if (myTeamPtr == 0 && myColor != 0)
            {
                for (int i = 0; i < candidateScratch.Count; i++)
                {
                    int c = candidateScratch[i].TeamColor;
                    if (c != 0 && c != myColor) { colorTeams = true; break; }
                }
            }

            int eligible = 0;
            int pick = -1;
            for (int i = 0; i < candidateScratch.Count; i++)
            {
                TeleportCandidate c = candidateScratch[i];
                bool sameTeam;
                if (myTeamPtr != 0) sameTeam = c.TeamPtr != 0 && c.TeamPtr == myTeamPtr;
                else sameTeam = colorTeams && c.TeamColor != 0 && c.TeamColor == myColor;
                if (sameTeam) continue;

                eligible++;
                if (rng.Next(eligible) == 0) pick = i;
            }
            if (pick < 0)
            {
                SetTeleportNotice("Aucun autre joueur à téléporter", now);
                return;
            }

            TeleportCandidate target = candidateScratch[pick];
            if (!WriteTeleportPosition(off, target.X, target.Y, target.Z))
            {
                SetTeleportNotice("Écriture mémoire refusée", now);
                return;
            }

            vx = target.X;
            vy = target.Y;
            vz = target.Z;
            hasVirtual = true;
            activeStatus = null;
            nextActiveStatusAt = 0;
            string who = target.Name.Length > 0 ? target.Name : Lang.T("un joueur");
            SetTeleportNotice(Lang.F("Téléporté vers {0}", who), now);
        }

        private string ReadPlayerName(long player, EspOffsets off)
        {
            if (off.InstanceNameContainer != 0)
            {
                long container = ReadU64(player + off.InstanceNameContainer);
                if (container != 0)
                {
                    int len;
                    if (ReadStdStringInto(container, out len) && len > 0)
                        return Encoding.UTF8.GetString(stdScratch, 0, len);
                }
            }
            if (off.PlayerDisplayName != 0)
            {
                int len;
                if (ReadStdStringInto(player + off.PlayerDisplayName, out len) && len > 0)
                    return Encoding.UTF8.GetString(stdScratch, 0, len);
            }
            return "";
        }

        private bool WriteTeleportPosition(EspOffsets off, float x, float y, float z)
        {
            if (rootPrim == 0) return false;
            posFloats[0] = x;
            posFloats[1] = y;
            posFloats[2] = z;
            if (!WritePositionBlock(rootPrim + off.PrimitivePosition, off.PrimitivePosition, off, posFloats)) return false;
            if (off.PrimitivePositionAlt != 0 && off.PrimitivePositionAlt != off.PrimitivePosition)
            {
                Buffer.BlockCopy(posFloats, 0, writeBuf, 0, 12);
                IntPtr written;
                if (!WriteProcessMemory(processHandle, new IntPtr(rootPrim + off.PrimitivePositionAlt), writeBuf, 12, out written)) return false;
                if (written.ToInt64() != 12) return false;
            }
            return true;
        }

        private bool WritePositionBlock(long baseAddr, long posOffset, EspOffsets off, float[] pos)
        {
            int length = 12;
            if (off.PrimitiveLinearVelocity != 0)
            {
                long relLin = off.PrimitiveLinearVelocity - posOffset;
                if (relLin >= 12 && relLin + 12 <= 128)
                {
                    length = (int)relLin + 12;
                    if (off.PrimitiveAngularVelocity != 0)
                    {
                        long relAng = off.PrimitiveAngularVelocity - posOffset;
                        if (relAng == relLin + 12 && relAng + 12 <= 128) length = (int)relAng + 12;
                    }
                }
            }
            Buffer.BlockCopy(pos, 0, writeBuf, 0, 12);
            if (length > 12) Array.Clear(writeBuf, 12, length - 12);
            IntPtr written;
            if (!WriteProcessMemory(processHandle, new IntPtr(baseAddr), writeBuf, length, out written)) return false;
            return written.ToInt64() == length;
        }

        private float camRightX;
        private float camRightZ;

        private readonly object silentGate = new object();
        private readonly byte[] silentOrig = new byte[36];
        private readonly byte[] silentBuf = new byte[36];
        private readonly byte[] silentPosBuf = new byte[12];
        private readonly float[] silentMat = new float[9];
        private bool silentSpoofed;
        private long silentAddr;

        private bool ReadCameraBasis(out float backX, out float backY, out float backZ)
        {
            backX = 0f; backY = 0f; backZ = 0f;
            if (boundCamera == 0) return false;
            if (!ReadBytes(boundCamera + offsets.CameraRotation, camBuf, 36)) return false;
            float m0 = BitConverter.ToSingle(camBuf, 0);
            float m1 = BitConverter.ToSingle(camBuf, 4);
            float m2 = BitConverter.ToSingle(camBuf, 8);
            float m3 = BitConverter.ToSingle(camBuf, 12);
            float m4 = BitConverter.ToSingle(camBuf, 16);
            float m5 = BitConverter.ToSingle(camBuf, 20);
            float m6 = BitConverter.ToSingle(camBuf, 24);
            float m7 = BitConverter.ToSingle(camBuf, 28);
            float m8 = BitConverter.ToSingle(camBuf, 32);
            if (!MemoryEsp.IsFinite(m0) || !MemoryEsp.IsFinite(m1) || !MemoryEsp.IsFinite(m2) ||
                !MemoryEsp.IsFinite(m3) || !MemoryEsp.IsFinite(m4) || !MemoryEsp.IsFinite(m5) ||
                !MemoryEsp.IsFinite(m6) || !MemoryEsp.IsFinite(m7) || !MemoryEsp.IsFinite(m8)) return false;
            // Columns: right = col0, up = col1, back = col2. Require unit-ish column lengths.
            float rightLen = m0 * m0 + m3 * m3 + m6 * m6;
            float upLen = m1 * m1 + m4 * m4 + m7 * m7;
            float backLen = m2 * m2 + m5 * m5 + m8 * m8;
            if (rightLen < 0.5f || rightLen > 1.5f) return false;
            if (upLen < 0.5f || upLen > 1.5f) return false;
            if (backLen < 0.5f || backLen > 1.5f) return false;
            backX = m2;
            backY = m5;
            backZ = m8;
            camRightX = m0;
            camRightZ = m6;
            return true;
        }

        // Writes the 9-float yaw rotation followed by the 3-float position into both copies of
        // the Primitive CFrame (0xB0.. and 0xF8.. in the dumped layout). The primary write also
        // covers AssemblyLinearVelocity/AssemblyAngularVelocity (0xE0/0xEC) with zeros so the
        // physics step stops applying gravity, walk velocity or spin between ticks.
        private bool WriteTransform(EspOffsets off, float[] yaw, float[] pos)
        {
            int rel = RelativePosition(off.PrimitiveRotation, off.PrimitivePosition);
            int primaryLen = rel + 12;
            primaryLen = ExtendForVelocity(primaryLen, rel, off, off.PrimitiveRotation, off.PrimitiveLinearVelocity, off.PrimitiveAngularVelocity);
            if (!WriteBlock(rootPrim + off.PrimitiveRotation, rel, yaw, pos, primaryLen)) return false;
            if (off.PrimitiveRotationAlt != 0 && off.PrimitivePositionAlt != 0)
            {
                int relAlt = RelativePosition(off.PrimitiveRotationAlt, off.PrimitivePositionAlt);
                if (!WriteBlock(rootPrim + off.PrimitiveRotationAlt, relAlt, yaw, pos, relAlt + 12)) return false;
            }
            return true;
        }

        private static int RelativePosition(long rotationOffset, long positionOffset)
        {
            long rel = positionOffset - rotationOffset;
            if (rel < 36 || rel > 48) rel = 36;
            return (int)rel;
        }

        private static int ExtendForVelocity(int length, int rel, EspOffsets off, long rotationOffset, long linearOffset, long angularOffset)
        {
            if (linearOffset == 0) return length;
            long relLin = linearOffset - rotationOffset;
            // Never overlap the position fields; the dumped layout puts velocity right after them.
            if (relLin < rel + 12 || relLin + 12 > 128) return length;
            int end = (int)relLin + 12;
            if (angularOffset != 0)
            {
                long relAng = angularOffset - rotationOffset;
                if (relAng == relLin + 12 && relAng + 12 <= 128) end = (int)relAng + 12;
            }
            return end > length ? end : length;
        }

        private bool WriteBlock(long baseAddr, int positionOffset, float[] yaw, float[] pos, int length)
        {
            Buffer.BlockCopy(yaw, 0, writeBuf, 0, 36);
            Buffer.BlockCopy(pos, 0, writeBuf, positionOffset, 12);
            int velocityStart = positionOffset + 12;
            if (length > velocityStart) Array.Clear(writeBuf, velocityStart, length - velocityStart);
            IntPtr written;
            if (!WriteProcessMemory(processHandle, new IntPtr(baseAddr), writeBuf, length, out written)) return false;
            return written.ToInt64() == length;
        }

        private bool IsForegroundRoblox()
        {
            if (pid == 0) return false;
            IntPtr fg = NativeMethods.GetForegroundWindow();
            if (fg == IntPtr.Zero) return false;
            uint fpid;
            NativeMethods.GetWindowThreadProcessId(fg, out fpid);
            return fpid == (uint)pid;
        }

        private void ResetVirtual()
        {
            hasVirtual = false;
            activeStatus = null;
        }

        private void InvalidateCharacter()
        {
            humanoid = 0;
            rootPart = 0;
            rootPrim = 0;
            nextResolveAt = 0;
            writeFailures = 0;
            ResetVirtual();
        }

        private void InvalidateBinding()
        {
            boundPlayers = 0;
            boundLocalPlayer = 0;
            boundWorkspace = 0;
            boundCamera = 0;
            boundModel = 0;
            humanoid = 0;
            rootPart = 0;
            rootPrim = 0;
            nextBindAt = 0;
            nextResolveAt = 0;
            nextCameraBindAt = 0;
            writeFailures = 0;
            ResetVirtual();
        }

        // Camera-only bind for silent aim: reads Workspace.CurrentCamera without touching the
        // character binding owned by fly/teleport, so the camera pointer is valid even when the
        // user never presses a fly or teleport key.
        private void EnsureCameraBinding(EspOffsets off, int now)
        {
            if (unchecked(now - nextCameraBindAt) < 0) return;
            nextCameraBindAt = unchecked(now + BindRefreshMs);
            if (processHandle == IntPtr.Zero || off == null) return;
            long fdm = ReadU64(moduleBase + off.FakeDataModelPointer);
            if (fdm == 0) return;
            long dm = ReadU64(fdm + off.FakeDataModelToDataModel);
            if (dm == 0) return;
            long ws = ReadU64(dm + off.DataModelWorkspace);
            if (ws == 0) return;
            long cam = ReadU64(ws + off.WorkspaceCurrentCamera);
            if (cam != 0) boundCamera = cam;
        }

        private void CloseProcess()
        {
            if (processHandle != IntPtr.Zero)
            {
                try { CloseHandle(processHandle); } catch { }
                processHandle = IntPtr.Zero;
            }
            pid = 0;
            moduleBase = 0;
            lastAccessError = "";
            lastCharacterError = "";
            InvalidateBinding();
        }

        private bool EnsureProcess(int now)
        {
            if (processHandle != IntPtr.Zero)
            {
                if (unchecked(now - nextProcessCheckAt) >= 0)
                {
                    nextProcessCheckAt = now + ProcessCheckMs;
                    uint exitCode;
                    bool alive = GetExitCodeProcess(processHandle, out exitCode) && exitCode == STILL_ACTIVE;
                    if (!alive)
                    {
                        CloseProcess();
                        return false;
                    }
                }
                return true;
            }

            if (unchecked(now - nextProcessScanAt) < 0) return false;
            nextProcessScanAt = now + ProcessCheckMs;

            Process chosen = null;
            Process[] list;
            try { list = Process.GetProcessesByName(processName); }
            catch { list = new Process[0]; }

            for (int i = 0; i < list.Length; i++)
            {
                Process p = list[i];
                if (chosen == null) chosen = p;
                else if (chosen.MainWindowHandle == IntPtr.Zero && p.MainWindowHandle != IntPtr.Zero)
                {
                    chosen.Dispose();
                    chosen = p;
                }
                else
                {
                    p.Dispose();
                }
            }
            if (chosen == null)
            {
                lastAccessError = "";
                return false;
            }

            try
            {
                int newPid = chosen.Id;
                long baseAddr = chosen.MainModule.BaseAddress.ToInt64();
                IntPtr h = OpenProcess(PROCESS_ACCESS, false, newPid);
                if (h == IntPtr.Zero)
                {
                    int err = Marshal.GetLastWin32Error();
                    lastAccessError = Lang.F("Accès écriture refusé (code {0})", err);
                    chosen.Dispose();
                    return false;
                }
                CloseProcess();
                processHandle = h;
                pid = newPid;
                moduleBase = baseAddr;
                lastAccessError = "";
                nextProcessCheckAt = unchecked(now + ProcessCheckMs);
                InvalidateBinding();
                return true;
            }
            catch (Exception ex)
            {
                lastAccessError = Lang.F("Roblox : {0}", ex.Message);
                return false;
            }
            finally
            {
                chosen.Dispose();
            }
        }

        private bool EnsureCharacter(EspOffsets off, int now)
        {
            bool haveBinding = boundPlayers != 0 && boundLocalPlayer != 0;
            if (!haveBinding || unchecked(now - nextBindAt) >= 0)
            {
                nextBindAt = unchecked(now + BindRefreshMs);
                if (!Bind(off) && !haveBinding)
                {
                    if (lastCharacterError.Length == 0) lastCharacterError = "Joueur local introuvable";
                    return false;
                }
            }
            if (boundLocalPlayer == 0)
            {
                lastCharacterError = "Joueur local introuvable";
                return false;
            }
            long model = ReadU64(boundLocalPlayer + off.PlayerModelInstance);
            if (model == 0)
            {
                boundModel = 0;
                humanoid = 0;
                rootPart = 0;
                rootPrim = 0;
                nextResolveAt = 0;
                writeFailures = 0;
                ResetVirtual();
                lastCharacterError = "Personnage introuvable — entre en partie";
                return false;
            }
            bool modelChanged = model != boundModel;
            if (!modelChanged && rootPrim != 0 && unchecked(now - nextResolveAt) < 0) return true;
            if (!modelChanged && rootPrim == 0 && nextResolveAt != 0 && unchecked(now - nextResolveAt) < 0) return false;

            bool hadValid = !modelChanged && rootPrim != 0;
            long newHumanoid;
            long newPart;
            long newPrim;
            if (!TryResolveCharacter(model, off, out newHumanoid, out newPart, out newPrim))
            {
                if (!hadValid)
                {
                    boundModel = model;
                    humanoid = 0;
                    rootPart = 0;
                    rootPrim = 0;
                    ResetVirtual();
                }
                nextResolveAt = unchecked(now + ResolveRetryMs);
                return hadValid;
            }

            // A periodic refresh of the same character keeps the virtual anchor untouched;
            // only a real model/primitive change re-anchors from live memory.
            if (modelChanged || newPrim != rootPrim) ResetVirtual();
            boundModel = model;
            humanoid = newHumanoid;
            rootPart = newPart;
            rootPrim = newPrim;
            nextResolveAt = unchecked(now + StructureRefreshMs);
            lastCharacterError = "";
            return true;
        }

        private bool Bind(EspOffsets off)
        {
            long fdm = ReadU64(moduleBase + off.FakeDataModelPointer);
            if (fdm == 0) return false;
            long dm = ReadU64(fdm + off.FakeDataModelToDataModel);
            if (dm == 0) return false;
            long ws = ReadU64(dm + off.DataModelWorkspace);
            if (ws == 0) return false;
            long players = FindChildByClass(dm, "Players", off);
            if (players == 0) return false;
            long cam = ReadU64(ws + off.WorkspaceCurrentCamera);
            if (cam == 0) return false;
            long lp = ReadU64(players + off.PlayersLocalPlayer);

            if (players != boundPlayers || lp != boundLocalPlayer)
            {
                boundModel = 0;
                humanoid = 0;
                rootPart = 0;
                rootPrim = 0;
                nextResolveAt = 0;
                writeFailures = 0;
                ResetVirtual();
            }
            boundWorkspace = ws;
            boundPlayers = players;
            boundLocalPlayer = lp;
            boundCamera = cam;
            return true;
        }

        private bool TryResolveCharacter(long model, EspOffsets off, out long outHumanoid, out long outPart, out long outPrim)
        {
            outHumanoid = 0;
            outPart = 0;
            outPrim = 0;

            long hum = 0;
            long hrp = 0;
            int count = FillChildren(model, off);
            for (int i = 0; i < count; i++)
            {
                long c = childScratch[i];
                if (hum == 0 && ClassEquals(c, "Humanoid", off))
                {
                    hum = c;
                    continue;
                }
                if (hrp == 0 && NameEquals(c, "HumanoidRootPart", off))
                {
                    if (ClassEquals(c, "Part", off) || ClassEquals(c, "MeshPart", off) || ClassEquals(c, "WedgePart", off))
                        hrp = c;
                }
            }
            if (hrp == 0 && hum != 0) hrp = ReadU64(hum + off.HumanoidRootPartRef);
            if (hrp == 0)
            {
                lastCharacterError = "HumanoidRootPart introuvable";
                return false;
            }
            long prim = ReadU64(hrp + off.BasePartPrimitive);
            if (prim == 0)
            {
                lastCharacterError = "Primitive du personnage introuvable";
                return false;
            }
            outHumanoid = hum;
            outPart = hrp;
            outPrim = prim;
            lastCharacterError = "";
            return true;
        }

        private static bool ValidPos(float x, float y, float z)
        {
            if (!MemoryEsp.IsFinite(x) || !MemoryEsp.IsFinite(y) || !MemoryEsp.IsFinite(z)) return false;
            if (Math.Abs(x) > MaxCoord || Math.Abs(y) > MaxCoord || Math.Abs(z) > MaxCoord) return false;
            return true;
        }

        private void Publish(bool active, bool bound, string status, int hz)
        {
            string outStatus = status ?? "";
            if (teleportNotice != null)
            {
                if (unchecked(Environment.TickCount - teleportNoticeUntil) < 0) outStatus = teleportNotice;
                else
                {
                    teleportNotice = null;
                    teleportNoticeUntil = 0;
                }
            }
            lock (gate)
            {
                statActive = active;
                statBound = bound;
                statStatus = outStatus;
                statX = vx;
                statY = vy;
                statZ = vz;
                statHz = hz;
            }
        }

        // ---------------------------------------------------------------- memory primitives

        private bool ReadBytes(long addr, byte[] buf, int len)
        {
            if (processHandle == IntPtr.Zero || addr < 0x10000) return false;
            IntPtr got;
            if (!ReadProcessMemory(processHandle, new IntPtr(addr), buf, len, out got)) return false;
            return got.ToInt64() == len;
        }

        private long ReadU64(long addr)
        {
            if (addr == 0 || !ReadBytes(addr, buf8, 8)) return 0;
            return unchecked((long)BitConverter.ToUInt64(buf8, 0));
        }

        private float ReadF32(long addr)
        {
            if (addr == 0 || !ReadBytes(addr, buf4, 4)) return 0f;
            return BitConverter.ToSingle(buf4, 0);
        }

        private int ReadI32(long addr)
        {
            if (addr == 0 || !ReadBytes(addr, buf4, 4)) return 0;
            return BitConverter.ToInt32(buf4, 0);
        }

        private bool ReadVec3(long addr, out float x, out float y, out float z)
        {
            x = 0f; y = 0f; z = 0f;
            if (!ReadBytes(addr, buf12, 12)) return false;
            x = BitConverter.ToSingle(buf12, 0);
            y = BitConverter.ToSingle(buf12, 4);
            z = BitConverter.ToSingle(buf12, 8);
            return true;
        }

        private bool ReadStdStringInto(long addr, out int length)
        {
            length = 0;
            if (!ReadBytes(addr, buf32, 32)) return false;
            ulong size = BitConverter.ToUInt64(buf32, 16);
            if (size > (ulong)stdScratch.Length) return false;
            if (size == 0) return true;
            int n = (int)size;
            if (size < 16)
            {
                Buffer.BlockCopy(buf32, 0, stdScratch, 0, n);
            }
            else
            {
                ulong ptr = BitConverter.ToUInt64(buf32, 0);
                if (ptr < 0x10000) return false;
                if (!ReadBytes((long)ptr, stdScratch, n)) return false;
            }
            length = n;
            return true;
        }

        private static bool AsciiEquals(byte[] data, int length, string text)
        {
            if (length != text.Length) return false;
            for (int i = 0; i < length; i++)
            {
                if (data[i] != (byte)text[i]) return false;
            }
            return true;
        }

        private bool NameEquals(long inst, string name, EspOffsets off)
        {
            if (inst == 0) return false;
            if (off.InstanceNameContainer != 0)
            {
                long container = ReadU64(inst + off.InstanceNameContainer);
                if (container != 0)
                {
                    int len;
                    if (ReadStdStringInto(container, out len) && AsciiEquals(stdScratch, len, name)) return true;
                }
            }
            return false;
        }

        private bool ClassEquals(long inst, string cls, EspOffsets off)
        {
            if (inst == 0) return false;
            long desc = ReadU64(inst + off.InstanceClassDescriptor);
            if (desc == 0) return false;
            long cn = ReadU64(desc + off.ClassDescriptorClassName);
            if (cn == 0) return false;
            int len;
            return ReadStdStringInto(cn, out len) && AsciiEquals(stdScratch, len, cls);
        }

        private int FillChildren(long inst, EspOffsets off)
        {
            childScratch.Clear();
            if (inst == 0) return 0;
            long vec = ReadU64(inst + off.InstanceChildrenStart);
            if (vec == 0) return 0;
            long begin = ReadU64(vec);
            long end = ReadU64(vec + off.InstanceChildrenEnd);
            if (begin == 0 || end <= begin) return 0;
            long span = end - begin;
            if (span > MaxChildBytes) return 0;
            int n = (int)(span / 16);
            if (n <= 0) return 0;
            int bytes = n * 16;
            if (!ReadBytes(begin, childrenRaw, bytes)) return 0;
            for (int i = 0; i < n; i++)
            {
                long c = BitConverter.ToInt64(childrenRaw, i * 16);
                if (c != 0) childScratch.Add(c);
            }
            return childScratch.Count;
        }

        private long FindChildByClass(long inst, string cls, EspOffsets off)
        {
            int count = FillChildren(inst, off);
            for (int i = 0; i < count; i++)
            {
                long c = childScratch[i];
                if (ClassEquals(c, cls, off)) return c;
            }
            return 0;
        }
    }
}
