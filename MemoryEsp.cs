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
    internal sealed class EspEntity
    {
        public float X1;
        public float Y1;
        public float X2;
        public float Y2;
        public string Name = "";
        public float Distance;
        public float Health;
        public float MaxHealth;
        public bool Friendly;
        public bool IsLocal;
        public float AimTorsoX;
        public float AimTorsoY;
        public float AimHeadX;
        public float AimHeadY;
        public bool VisibleTorso = true;
        public bool VisibleHead = true;
        // World-space data used by the ragebot teleport. OnScreen is false for players
        // outside the viewport; those live only in EspSnapshot.AllEntities.
        public bool OnScreen;
        public bool HasWorldPos;
        public float WorldX;
        public float WorldY;
        public float WorldZ;
        public bool HasFacing;
        public float ForwardX;
        public float ForwardZ;
    }

    internal sealed class EspPlayerInfo
    {
        public string Name = "";
        public string DisplayName = "";
        public int Team;
        public bool IsLocal;
        public bool HasCharacter;
    }

    internal sealed class EspSnapshot
    {
        public bool Bound;
        public bool Error;
        public string Status = "ESP en attente de Roblox";
        public List<EspEntity> Entities = new List<EspEntity>();
        public List<EspEntity> AllEntities = new List<EspEntity>();
        public List<EspPlayerInfo> Players = new List<EspPlayerInfo>();
        public float BaseX;
        public float BaseY;
        public bool CamValid;
        public float CamX;
        public float CamY;
        public float CamZ;
        public float CamLookX;
        public float CamLookY;
        public float CamLookZ;
        public float CamRightX;
        public float CamRightZ;
        public int PlayersWithCharacter;
        public int PlayerNodes;
        public int FrameMs;
        public int Fps;

        public EspSnapshot Clone()
        {
            EspSnapshot c = new EspSnapshot();
            c.Bound = Bound;
            c.Error = Error;
            c.Status = Status;
            c.Entities = new List<EspEntity>(Entities);
            c.AllEntities = new List<EspEntity>(AllEntities);
            c.Players = new List<EspPlayerInfo>(Players);
            c.BaseX = BaseX;
            c.BaseY = BaseY;
            c.CamValid = CamValid;
            c.CamX = CamX;
            c.CamY = CamY;
            c.CamZ = CamZ;
            c.CamLookX = CamLookX;
            c.CamLookY = CamLookY;
            c.CamLookZ = CamLookZ;
            c.CamRightX = CamRightX;
            c.CamRightZ = CamRightZ;
            c.PlayersWithCharacter = PlayersWithCharacter;
            c.PlayerNodes = PlayerNodes;
            c.FrameMs = FrameMs;
            c.Fps = Fps;
            return c;
        }
    }

    // Offsets for the memory layout of one Roblox client build. Loaded from esp_offsets.ini so a
    // Roblox update only needs a new table, not a rebuild.
    internal sealed class EspOffsets
    {
        // Defaults dumped for Roblox version-dad5a61e875c45b3 (0.751.0.7511608).
        public long FakeDataModelPointer = 0x940F410L;
        public long FakeDataModelToDataModel = 0x1F8L;
        public long VisualEnginePointer = 0x8E898F8L;
        public long VisualEngineViewMatrix = 0x1B0L;
        public long DataModelWorkspace = 0x168L;
        public long InstanceClassDescriptor = 0x18L;
        public long ClassDescriptorClassName = 0x8L;
        public long InstanceNameContainer = 0x68L;
        public long InstanceChildrenStart = 0x70L;
        public long InstanceChildrenEnd = 0x8L;
        public long WorkspaceCurrentCamera = 0x4D0L;
        public long CameraRotation = 0xC0L;
        public long CameraPosition = 0xE4L;
        public long PlayersLocalPlayer = 0x118L;
        public long PlayerModelInstance = 0x2D0L;
        public long PlayerTeam = 0x310L;
        public long PlayerTeamColor = 0x3ECL;
        public long PlayerDisplayName = 0x120L;
        public long HumanoidHealth = 0x184L;
        public long HumanoidMaxHealth = 0x1A0L;
        public long HumanoidRootPartRef = 0x460L;
        public long BasePartPrimitive = 0x178L;
        public long BasePartTransparency = 0x118L;
        public long PrimitiveRotation = 0xB0L;
        public long PrimitivePosition = 0xD4L;
        public long PrimitiveRotationAlt = 0xF8L;
        public long PrimitivePositionAlt = 0x11CL;
        public long PrimitiveLinearVelocity = 0xE0L;
        public long PrimitiveAngularVelocity = 0xECL;
        public long PrimitiveSize = 0x1C4L;

        public static EspOffsets Load(string path)
        {
            EspOffsets o = new EspOffsets();
            if (string.IsNullOrEmpty(path) || !File.Exists(path)) return o;

            string[] lines;
            try { lines = File.ReadAllLines(path, Encoding.UTF8); }
            catch { return o; }

            for (int i = 0; i < lines.Length; i++)
            {
                string line = lines[i].Trim();
                if (line.Length == 0 || line[0] == '#' || line[0] == ';' || line[0] == '[') continue;
                int eq = line.IndexOf('=');
                if (eq <= 0) continue;
                string key = line.Substring(0, eq).Trim().ToLowerInvariant();
                string val = line.Substring(eq + 1);
                int cut = val.IndexOfAny(new char[] { ';', '#' });
                if (cut >= 0) val = val.Substring(0, cut);
                val = val.Trim();

                switch (key)
                {
                    case "fakedatamodelpointer": o.FakeDataModelPointer = Parse(val, o.FakeDataModelPointer); break;
                    case "fakedatamodeltodatamodel": o.FakeDataModelToDataModel = Parse(val, o.FakeDataModelToDataModel); break;
                    case "visualenginepointer": o.VisualEnginePointer = Parse(val, o.VisualEnginePointer); break;
                    case "viewmatrix": o.VisualEngineViewMatrix = Parse(val, o.VisualEngineViewMatrix); break;
                    case "workspace": o.DataModelWorkspace = Parse(val, o.DataModelWorkspace); break;
                    case "classdescriptor": o.InstanceClassDescriptor = Parse(val, o.InstanceClassDescriptor); break;
                    case "classdescriptorclassname": o.ClassDescriptorClassName = Parse(val, o.ClassDescriptorClassName); break;
                    case "namecontainer": o.InstanceNameContainer = Parse(val, o.InstanceNameContainer); break;
                    case "childrenstart": o.InstanceChildrenStart = Parse(val, o.InstanceChildrenStart); break;
                    case "childrenend": o.InstanceChildrenEnd = Parse(val, o.InstanceChildrenEnd); break;
                    case "currentcamera": o.WorkspaceCurrentCamera = Parse(val, o.WorkspaceCurrentCamera); break;
                    case "camerarotation": o.CameraRotation = Parse(val, o.CameraRotation); break;
                    case "cameraposition": o.CameraPosition = Parse(val, o.CameraPosition); break;
                    case "localplayer": o.PlayersLocalPlayer = Parse(val, o.PlayersLocalPlayer); break;
                    case "modelinstance": o.PlayerModelInstance = Parse(val, o.PlayerModelInstance); break;
                    case "team": o.PlayerTeam = Parse(val, o.PlayerTeam); break;
                    case "teamcolor": o.PlayerTeamColor = Parse(val, o.PlayerTeamColor); break;
                    case "displayname": o.PlayerDisplayName = Parse(val, o.PlayerDisplayName); break;
                    case "health": o.HumanoidHealth = Parse(val, o.HumanoidHealth); break;
                    case "maxhealth": o.HumanoidMaxHealth = Parse(val, o.HumanoidMaxHealth); break;
                    case "humanoidrootpart": o.HumanoidRootPartRef = Parse(val, o.HumanoidRootPartRef); break;
                    case "primitive": o.BasePartPrimitive = Parse(val, o.BasePartPrimitive); break;
                    case "transparency": o.BasePartTransparency = Parse(val, o.BasePartTransparency); break;
                    case "primitiverotation": o.PrimitiveRotation = Parse(val, o.PrimitiveRotation); break;
                    case "primitiveposition": o.PrimitivePosition = Parse(val, o.PrimitivePosition); break;
                    case "primitiverotationalt": o.PrimitiveRotationAlt = Parse(val, o.PrimitiveRotationAlt); break;
                    case "primitivepositionalt": o.PrimitivePositionAlt = Parse(val, o.PrimitivePositionAlt); break;
                    case "primitivelinearvelocity": o.PrimitiveLinearVelocity = Parse(val, o.PrimitiveLinearVelocity); break;
                    case "primitiveangularvelocity": o.PrimitiveAngularVelocity = Parse(val, o.PrimitiveAngularVelocity); break;
                    case "primitivesize": o.PrimitiveSize = Parse(val, o.PrimitiveSize); break;
                }
            }
            return o;
        }

        private static long Parse(string text, long fallback)
        {
            text = text.Trim();
            if (text.Length == 0) return fallback;
            try
            {
                if (text.StartsWith("0x", StringComparison.OrdinalIgnoreCase))
                {
                    return Convert.ToInt64(text.Substring(2), 16);
                }
                long n;
                if (long.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out n)) return n;
            }
            catch { }
            return fallback;
        }
    }

    // One solid workspace BasePart reduced to a centred oriented box. Rotation is the raw
    // Primitive Matrix3x3 (row-major, columns are the local axes in world space).
    internal sealed class BlockerBox
    {
        public float Cx, Cy, Cz;
        public float Hx, Hy, Hz;
        public float M0, M1, M2, M3, M4, M5, M6, M7, M8;
        public float Radius;
    }

    // External ESP driven by the game memory itself: FakeDataModel -> DataModel -> Players ->
    // Player.ModelInstance -> character parts. No pixels, no model, walls are irrelevant because
    // the 3D positions come from the engine and only the camera view matrix projects them.
    internal sealed class MemoryEsp : IDisposable
    {
        private const uint PROCESS_VM_READ = 0x0010;
        private const uint PROCESS_QUERY_INFORMATION = 0x0400;
        private const uint PROCESS_ACCESS = PROCESS_VM_READ | PROCESS_QUERY_INFORMATION;
        private const int MaxStringChars = 512;
        private const long MaxChildrenBytes = 16L * 4096L;
        // The per-frame work is now only position/health reads on cached handles, so the loop can
        // sample fast enough for a 120 Hz overlay without burning CPU.
        private const int LoopSleepMs = 2;
        // Roster and character handles change rarely; re-walking the Players/Model trees every
        // frame was what kept the old 8 ms loop far below the overlay refresh rate.
        private const int RosterRefreshMs = 250;
        private const int StructureRefreshMs = 1000;
        private const int ResolveRetryMs = 100;
        private const int PositionRetryMs = 30;
        // Screen aim points projected from the same HumanoidRootPart position as the ESP box.
        // They stay accurate even when EspBoxHeight is enlarged for visibility.
        private const float AimTorsoOffsetStuds = 0.45f;
        private const float AimHeadOffsetStuds = 1.5f;
        private const int WallBlockRefreshMs = 900;
        private const int MaxWallNodes = 14000;
        private const int MaxBlockerBoxes = 4096;
        private const int MaxWallDepth = 4;
        private const float MinBlockerExtent = 0.08f;
        private const float MaxBlockerExtent = 20000f;

        // Cached handles for one Player instance. Name/team/model are re-read on roster refresh;
        // Humanoid/HumanoidRootPart/primitive pointers are re-resolved on model change or every
        // StructureRefreshMs, so the hot loop only reads health and position.
        private sealed class CachedPlayer
        {
            public long Player;
            public string Name = "";
            public string DisplayName = "";
            public int Team;
            public long TeamPtr;
            public bool IsLocal;
            public long Model;
            public long Humanoid;
            public long RootPart;
            public long Primitive;
            public float MaxHealth = 100f;
            public bool StructureValid;
            public int NextResolveAt;
        }

        private readonly string offsetsPath;
        private readonly string processName;
        private readonly object gate = new object();
        private readonly List<EspEntity> emptyEntities = new List<EspEntity>();
        private readonly List<CachedPlayer> cachedPlayers = new List<CachedPlayer>();
        private readonly List<BlockerBox> blockers = new List<BlockerBox>();
        private int nextRosterAt;
        private int nextBlockersAt;
        private int loopFps;

        private Thread thread;
        private volatile bool running;
        private volatile Settings settings = new Settings();

        private EspSnapshot snapshot = new EspSnapshot();
        private EspOffsets offsets;
        private DateTime offsetsStamp;

        // Process/state, touched only by the ESP thread.
        private IntPtr processHandle = IntPtr.Zero;
        private int pid;
        private long moduleBase;
        private IntPtr gameHwnd;
        private int nextProcessScanAt;
        private int nextProcessCheckAt;
        private int nextBindAt;
        private string lastAccessError = "";

        private long boundDataModel;
        private long boundWorkspace;
        private long boundPlayers;
        private long boundLocalPlayer;
        private long boundVisualEngine;
        private long boundCamera;
        private int boundAt;

        // Reusable scratch buffers: only the ESP thread touches them.
        private readonly byte[] buf8 = new byte[8];
        private readonly byte[] buf4 = new byte[4];
        private readonly byte[] buf12 = new byte[12];
        private readonly byte[] buf36 = new byte[36];
        private readonly byte[] buf32 = new byte[32];
        private readonly byte[] buf64 = new byte[64];
        private readonly float[] matrix = new float[16];

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern IntPtr OpenProcess(uint access, bool inherit, int pid);
        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool CloseHandle(IntPtr h);
        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool ReadProcessMemory(IntPtr h, IntPtr addr, byte[] buf, int size, out IntPtr read);

        public MemoryEsp(string offsetsPath) : this(offsetsPath, "RobloxPlayerBeta")
        {
        }

        internal MemoryEsp(string offsetsPath, string processName)
        {
            this.offsetsPath = offsetsPath;
            this.processName = string.IsNullOrEmpty(processName) ? "RobloxPlayerBeta" : processName;
            offsets = EspOffsets.Load(offsetsPath);
            offsetsStamp = ReadStamp(offsetsPath);
        }

        public void ApplySettings(Settings s)
        {
            if (s == null) return;
            settings = s.Clone();
        }

        public void Start()
        {
            if (thread != null) return;
            running = true;
            Thread t = new Thread(Loop);
            t.IsBackground = true;
            t.Name = "esp-memory";
            thread = t;
            t.Start();
        }

        public void Stop()
        {
            running = false;
            Thread t = thread;
            if (t != null)
            {
                t.Join(1500);
                thread = null;
            }
            CloseProcess();
        }

        public void Dispose()
        {
            Stop();
        }

        public EspSnapshot GetSnapshot()
        {
            lock (gate)
            {
                return snapshot.Clone();
            }
        }

        private void Publish(EspSnapshot s)
        {
            lock (gate)
            {
                snapshot = s;
            }
        }

        private void Loop()
        {
            int frameCount = 0;
            int rateStart = Environment.TickCount;
            while (running)
            {
                Settings s = settings;
                if (s == null) s = new Settings();
                if (!s.EspEnabled)
                {
                    PublishStatus("ESP désactivé", false, false);
                    Thread.Sleep(60);
                    continue;
                }

                Stopwatch sw = Stopwatch.StartNew();
                try
                {
                    Update(s, sw);
                }
                catch (Exception ex)
                {
                    PublishStatus(Lang.F("Erreur ESP : {0}", ex.Message), true, false);
                }
                sw.Stop();

                frameCount++;
                int now = Environment.TickCount;
                int elapsed = unchecked(now - rateStart);
                if (elapsed >= 1000)
                {
                    loopFps = (int)Math.Round(frameCount * 1000.0 / elapsed);
                    frameCount = 0;
                    rateStart = now;
                }
                Thread.Sleep(LoopSleepMs);
            }
            CloseProcess();
        }

        private void PublishStatus(string status, bool error, bool bound)
        {
            EspSnapshot s = new EspSnapshot();
            s.Status = status ?? "";
            s.Error = error;
            s.Bound = bound;
            s.Fps = loopFps;
            Publish(s);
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

        private void InvalidateBinding()
        {
            boundDataModel = 0;
            boundWorkspace = 0;
            boundPlayers = 0;
            boundLocalPlayer = 0;
            boundCamera = 0;
            nextBindAt = 0;
            cachedPlayers.Clear();
            blockers.Clear();
            nextBlockersAt = 0;
            nextRosterAt = 0;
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
            gameHwnd = IntPtr.Zero;
            lastAccessError = "";
            InvalidateBinding();
        }

        // Finds RobloxPlayerBeta, opens a read-only handle and resolves its main module base.
        private bool EnsureProcess(int now)
        {
            if (processHandle != IntPtr.Zero)
            {
                if (unchecked(now - nextProcessCheckAt) >= 0)
                {
                    nextProcessCheckAt = now + 500;
                    bool alive = false;
                    try
                    {
                        using (Process p = Process.GetProcessById(pid))
                        {
                            alive = !p.HasExited;
                            if (gameHwnd == IntPtr.Zero) gameHwnd = p.MainWindowHandle;
                        }
                    }
                    catch { alive = false; }
                    if (!alive)
                    {
                        CloseProcess();
                        return false;
                    }
                }
                return true;
            }

            if (unchecked(now - nextProcessScanAt) < 0) return false;
            nextProcessScanAt = now + 500;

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
                IntPtr hwnd = chosen.MainWindowHandle;
                IntPtr h = OpenProcess(PROCESS_ACCESS, false, newPid);
                if (h == IntPtr.Zero)
                {
                    int err = Marshal.GetLastWin32Error();
                    lastAccessError = Lang.F("Accès mémoire refusé (code {0})", err);
                    chosen.Dispose();
                    return false;
                }
                CloseProcess();
                processHandle = h;
                pid = newPid;
                moduleBase = baseAddr;
                gameHwnd = hwnd;
                lastAccessError = "";
                nextProcessCheckAt = unchecked(now + 500);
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

        private void Update(Settings s, Stopwatch sw)
        {
            int now = Environment.TickCount;
            ReloadOffsetsIfChanged();

            if (!EnsureProcess(now))
            {
                PublishStatus(lastAccessError.Length > 0 ? lastAccessError : "Roblox introuvable — lance le jeu", lastAccessError.Length > 0, false);
                return;
            }

            EspOffsets off = offsets;
            if (!Bind(off, now))
            {
                PublishStatus("Recherche du DataModel…", false, false);
                return;
            }

            // Client area of the Roblox window in desktop pixels = the 3D viewport the matrix maps to.
            NativeMethods.RECT rc;
            if (gameHwnd == IntPtr.Zero || !NativeMethods.GetClientRect(gameHwnd, out rc))
            {
                PublishStatus("Fenêtre Roblox indisponible", false, false);
                return;
            }
            float sw2 = rc.Right - rc.Left;
            float sh2 = rc.Bottom - rc.Top;
            if (sw2 < 320f || sh2 < 240f)
            {
                PublishStatus("Fenêtre Roblox indisponible", false, false);
                return;
            }
            NativeMethods.POINT origin = new NativeMethods.POINT();
            if (!NativeMethods.ClientToScreen(gameHwnd, ref origin))
            {
                PublishStatus("Fenêtre Roblox indisponible", false, false);
                return;
            }

            if (!ReadBytes(boundVisualEngine + off.VisualEngineViewMatrix, buf64, 64))
            {
                PublishStatus("Matrice caméra indisponible", false, false);
                return;
            }
            bool matrixValid = true;
            for (int i = 0; i < 16; i++)
            {
                float mv = BitConverter.ToSingle(buf64, i * 4);
                matrix[i] = mv;
                if (float.IsNaN(mv) || float.IsInfinity(mv) || Math.Abs(mv) > 1e6f) matrixValid = false;
            }
            if (!matrixValid || (matrix[0] == 0f && matrix[5] == 0f && matrix[10] == 0f))
            {
                PublishStatus("Matrice caméra indisponible", false, false);
                return;
            }

            float camX, camY, camZ;
            if (boundCamera == 0 || !ReadVec3(boundCamera + off.CameraPosition, out camX, out camY, out camZ))
            {
                InvalidateBinding();
                PublishStatus("Recherche du DataModel…", false, false);
                return;
            }
            if (!IsFinite(camX) || !IsFinite(camY) || !IsFinite(camZ) ||
                Math.Abs(camX) > 1e7f || Math.Abs(camY) > 1e7f || Math.Abs(camZ) > 1e7f)
            {
                PublishStatus("Recherche du DataModel…", false, false);
                return;
            }

            bool camValid = false;
            float camLookX = 0f, camLookY = 0f, camLookZ = 0f, camRightXv = 0f, camRightZv = 0f;
            if (off.CameraRotation != 0 && ReadBytes(boundCamera + off.CameraRotation, buf64, 36))
            {
                float cm0 = BitConverter.ToSingle(buf64, 0);
                float cm1 = BitConverter.ToSingle(buf64, 4);
                float cm2 = BitConverter.ToSingle(buf64, 8);
                float cm3 = BitConverter.ToSingle(buf64, 12);
                float cm4 = BitConverter.ToSingle(buf64, 16);
                float cm5 = BitConverter.ToSingle(buf64, 20);
                float cm6 = BitConverter.ToSingle(buf64, 24);
                float cm7 = BitConverter.ToSingle(buf64, 28);
                float cm8 = BitConverter.ToSingle(buf64, 32);
                if (IsFinite(cm0) && IsFinite(cm1) && IsFinite(cm2) &&
                    IsFinite(cm3) && IsFinite(cm4) && IsFinite(cm5) &&
                    IsFinite(cm6) && IsFinite(cm7) && IsFinite(cm8))
                {
                    // CFrame columns: right = col0, up = col1, back = col2; look = -back.
                    float rightLen = cm0 * cm0 + cm3 * cm3 + cm6 * cm6;
                    float upLen = cm1 * cm1 + cm4 * cm4 + cm7 * cm7;
                    float backLen = cm2 * cm2 + cm5 * cm5 + cm8 * cm8;
                    if (rightLen >= 0.5f && rightLen <= 1.5f &&
                        upLen >= 0.5f && upLen <= 1.5f &&
                        backLen >= 0.5f && backLen <= 1.5f)
                    {
                        float rl = (float)Math.Sqrt(rightLen);
                        float bl = (float)Math.Sqrt(backLen);
                        camValid = true;
                        camLookX = -cm2 / bl;
                        camLookY = -cm5 / bl;
                        camLookZ = -cm8 / bl;
                        camRightXv = cm0 / rl;
                        camRightZv = cm6 / rl;
                    }
                }
            }

            int myTeam = boundLocalPlayer != 0 ? ReadI32(boundLocalPlayer + off.PlayerTeamColor) : 0;
            long myTeamPtr = boundLocalPlayer != 0 && off.PlayerTeam != 0 ? ReadU64(boundLocalPlayer + off.PlayerTeam) : 0;
            float height = (float)s.EspBoxHeight;
            if (height < 2f) height = 5.6f;
            float half = height * 0.5f;
            float maxDist = s.EspMaxDistance;
            if (maxDist < 10f) maxDist = 1000f;

            List<EspEntity> entities = new List<EspEntity>();
            List<EspEntity> allEntities = new List<EspEntity>();
            List<EspPlayerInfo> roster = new List<EspPlayerInfo>();
            if (cachedPlayers.Count == 0 || unchecked(now - nextRosterAt) >= 0) RefreshRoster(off, now);
            if (s.WallCheck) RefreshBlockers(off, now);

            // TeamColor is only trusted as a team identity when the roster shows more than one
            // team color. Free-for-all lobbies share the same default BrickColor and must keep
            // showing every player; Team instances (when present) are compared by pointer instead.
            bool colorTeams = false;
            if (myTeamPtr == 0 && myTeam != 0)
            {
                for (int i = 0; i < cachedPlayers.Count; i++)
                {
                    CachedPlayer other = cachedPlayers[i];
                    if (other.Team != 0 && other.Team != myTeam) { colorTeams = true; break; }
                }
            }

            int playerNodes = cachedPlayers.Count;
            int withCharacter = 0;
            float clientLeft = origin.X;
            float clientTop = origin.Y;

            for (int i = 0; i < cachedPlayers.Count; i++)
            {
                CachedPlayer cp = cachedPlayers[i];
                long model = cp.Player != 0 ? ReadU64(cp.Player + off.PlayerModelInstance) : 0;

                EspPlayerInfo info = new EspPlayerInfo();
                info.Name = cp.Name;
                info.DisplayName = cp.DisplayName;
                info.Team = cp.Team;
                info.IsLocal = cp.IsLocal;
                info.HasCharacter = model != 0;
                roster.Add(info);

                if (model == 0) continue;
                withCharacter++;
                if (cp.IsLocal && !s.EspShowSelf) continue;
                if (s.EspOnlySelected && !IsSelected(s.EspSelectedPlayers, cp.Name)) continue;

                bool sameTeam;
                if (myTeamPtr != 0) sameTeam = cp.TeamPtr != 0 && cp.TeamPtr == myTeamPtr;
                else sameTeam = colorTeams && cp.Team != 0 && cp.Team == myTeam;
                if (!cp.IsLocal && s.EspExcludeTeam && !s.EspOnlySelected && sameTeam) continue;

                // Name/team/model come from the cached roster; only health and position are read
                // per frame. Character handles are re-walked on model change or after the TTL.
                if (!cp.StructureValid || model != cp.Model || unchecked(now - cp.NextResolveAt) >= 0)
                {
                    if (!ResolveCharacter(cp, model, off, now)) continue;
                }

                float hp = ReadF32(cp.Humanoid + off.HumanoidHealth);
                if (!(hp > 0f) || float.IsNaN(hp) || float.IsInfinity(hp)) continue;
                float maxHp = cp.MaxHealth;
                if (!(maxHp > 0f) || float.IsNaN(maxHp) || float.IsInfinity(maxHp)) maxHp = 100f;

                float px, py, pz;
                if (!ReadVec3(cp.Primitive + off.PrimitivePosition, out px, out py, out pz))
                {
                    // Primitive pointer went stale under us: schedule a quick re-resolve instead of
                    // hammering the dead pointer every frame.
                    cp.StructureValid = false;
                    cp.NextResolveAt = unchecked(now + PositionRetryMs);
                    continue;
                }
                if (float.IsNaN(px) || float.IsNaN(py) || float.IsNaN(pz)) continue;
                if (Math.Abs(px) > 1e7f || Math.Abs(py) > 1e7f || Math.Abs(pz) > 1e7f) continue;

                // Ragebot prediction: lead the projected aim point by the primitive's linear
                // velocity. Missing/stale velocity simply leaves the current position.
                float apx = px, apy = py, apz = pz;
                if (s.RageEnabled && s.RagePredictionMs > 0 && off.PrimitiveLinearVelocity != 0)
                {
                    float vx, vy, vz;
                    if (ReadVec3(cp.Primitive + off.PrimitiveLinearVelocity, out vx, out vy, out vz) &&
                        IsFinite(vx) && IsFinite(vy) && IsFinite(vz) &&
                        Math.Abs(vx) < 500f && Math.Abs(vy) < 500f && Math.Abs(vz) < 500f)
                    {
                        float lead = s.RagePredictionMs * 0.001f;
                        apx += vx * lead;
                        apy += vy * lead;
                        apz += vz * lead;
                    }
                }

                float facingX = 0f, facingZ = 0f;
                bool hasFacing = false;
                if (off.PrimitiveRotation != 0 && ReadBytes(cp.Primitive + off.PrimitiveRotation, buf64, 36))
                {
                    float rm2 = BitConverter.ToSingle(buf64, 8);
                    float rm8 = BitConverter.ToSingle(buf64, 32);
                    if (IsFinite(rm2) && IsFinite(rm8))
                    {
                        // Forward is -col2, flattened to the ground plane for a yaw-only placement.
                        float fx = -rm2, fz = -rm8;
                        float fl = (float)Math.Sqrt(fx * fx + fz * fz);
                        if (fl > 0.1f)
                        {
                            facingX = fx / fl;
                            facingZ = fz / fl;
                            hasFacing = true;
                        }
                    }
                }

                float ddx = px - camX;
                float ddy = py - camY;
                float ddz = pz - camZ;
                float distSq = ddx * ddx + ddy * ddy + ddz * ddz;
                float dist = (float)Math.Sqrt(distSq);
                bool friendly = cp.IsLocal || sameTeam;

                // Ragebot teleport needs world positions even when the player is off-screen.
                // Only hostile living players enter AllEntities; ESP boxes stay viewport-bound below.
                if (!cp.IsLocal && !friendly && distSq >= 0.0625f && distSq <= 25000000f)
                {
                    EspEntity we = new EspEntity();
                    we.Name = cp.Name ?? "";
                    we.Distance = dist;
                    we.Health = hp;
                    we.MaxHealth = maxHp;
                    we.Friendly = false;
                    we.IsLocal = false;
                    we.OnScreen = false;
                    we.HasWorldPos = true;
                    we.WorldX = px;
                    we.WorldY = py;
                    we.WorldZ = pz;
                    we.HasFacing = hasFacing;
                    we.ForwardX = facingX;
                    we.ForwardZ = facingZ;
                    allEntities.Add(we);
                }

                if (distSq > maxDist * maxDist || distSq < 0.0625f) continue;

                float topX, topY, botX, botY;
                if (!WorldToScreen(matrix, px, py + half, pz, sw2, sh2, out topX, out topY)) continue;
                if (!WorldToScreen(matrix, px, py - half, pz, sw2, sh2, out botX, out botY)) continue;

                float boxH = botY - topY;
                if (!IsFinite(boxH) || boxH < 5f || boxH > 100000f) continue;
                float boxW = boxH * 0.5f;
                float cx = (topX + botX) * 0.5f;
                float x1 = clientLeft + cx - boxW * 0.5f;
                float x2 = clientLeft + cx + boxW * 0.5f;
                float y1 = clientTop + topY;
                float y2 = clientTop + botY;

                if (!IsFinite(x1) || !IsFinite(x2) || !IsFinite(y1) || !IsFinite(y2)) continue;
                if (x2 < clientLeft || x1 > clientLeft + sw2 || y2 < clientTop || y1 > clientTop + sh2) continue;

                float aimTX, aimTY, aimHX, aimHY;
                if (WorldToScreen(matrix, apx, apy + AimTorsoOffsetStuds, apz, sw2, sh2, out aimTX, out aimTY))
                {
                    aimTX += clientLeft;
                    aimTY += clientTop;
                }
                else
                {
                    aimTX = float.NaN;
                    aimTY = float.NaN;
                }
                if (WorldToScreen(matrix, apx, apy + AimHeadOffsetStuds, apz, sw2, sh2, out aimHX, out aimHY))
                {
                    aimHX += clientLeft;
                    aimHY += clientTop;
                }
                else
                {
                    aimHX = float.NaN;
                    aimHY = float.NaN;
                }

                bool visibleTorso = true;
                bool visibleHead = true;
                if (s.WallCheck && blockers.Count > 0)
                {
                    visibleTorso = !IsSegmentBlocked(blockers, camX, camY, camZ, px, py + AimTorsoOffsetStuds, pz);
                    visibleHead = !IsSegmentBlocked(blockers, camX, camY, camZ, px, py + AimHeadOffsetStuds, pz);
                }

                EspEntity e = new EspEntity();
                e.X1 = x1;
                e.Y1 = y1;
                e.X2 = x2;
                e.Y2 = y2;
                e.Name = cp.Name ?? "";
                e.Distance = dist;
                e.Health = hp;
                e.MaxHealth = maxHp;
                e.Friendly = friendly;
                e.IsLocal = cp.IsLocal;
                e.AimTorsoX = aimTX;
                e.AimTorsoY = aimTY;
                e.AimHeadX = aimHX;
                e.AimHeadY = aimHY;
                e.VisibleTorso = visibleTorso;
                e.VisibleHead = visibleHead;
                e.OnScreen = true;
                e.HasWorldPos = true;
                e.WorldX = px;
                e.WorldY = py;
                e.WorldZ = pz;
                e.HasFacing = hasFacing;
                e.ForwardX = facingX;
                e.ForwardZ = facingZ;
                entities.Add(e);
            }

            entities.Sort(CompareByDistanceDescending);

            EspSnapshot snap = new EspSnapshot();
            snap.Bound = true;
            snap.BaseX = clientLeft + sw2 * 0.5f;
            snap.BaseY = clientTop + sh2;
            snap.Entities = entities;
            snap.AllEntities = allEntities;
            snap.Players = roster;
            snap.CamValid = camValid;
            snap.CamX = camX;
            snap.CamY = camY;
            snap.CamZ = camZ;
            snap.CamLookX = camLookX;
            snap.CamLookY = camLookY;
            snap.CamLookZ = camLookZ;
            snap.CamRightX = camRightXv;
            snap.CamRightZ = camRightZv;
            snap.PlayersWithCharacter = withCharacter;
            snap.PlayerNodes = playerNodes;
            snap.FrameMs = (int)sw.ElapsedMilliseconds;
            snap.Fps = loopFps;
            if (withCharacter == 0)
            {
                snap.Status = Lang.T("Mémoire OK · en attente d'une partie");
            }
            else if (entities.Count == 0)
            {
                if (s.EspOnlySelected)
                {
                    snap.Status = Lang.F("Mémoire OK · aucun joueur sélectionné à l'écran ({0} personnage(s))", withCharacter);
                }
                else
                {
                    snap.Status = Lang.F("Mémoire OK · {0} personnage(s) hors portée", withCharacter);
                }
            }
            else
            {
                snap.Status = Lang.F("Mémoire OK · {0} cible(s) ESP / {1} personnage(s)", entities.Count, withCharacter);
            }
            Publish(snap);
        }

        // Rebuilds the cached list of solid workspace parts used by the wall check. Runs on the
        // ESP thread once every WallBlockRefreshMs while the option is enabled; character models
        // are skipped so a player never blocks the shot on himself.
        private void RefreshBlockers(EspOffsets off, int now)
        {
            if (unchecked(now - nextBlockersAt) < 0) return;
            nextBlockersAt = unchecked(now + WallBlockRefreshMs);
            blockers.Clear();
            if (boundWorkspace == 0) return;

            HashSet<long> skip = new HashSet<long>();
            for (int i = 0; i < cachedPlayers.Count; i++)
            {
                long model = cachedPlayers[i].Model;
                if (model != 0) skip.Add(model);
            }
            int visited = 0;
            CollectBlockers(boundWorkspace, 0, off, skip, blockers, ref visited);
        }

        private static bool IsPartClass(string cls)
        {
            return cls == "Part" || cls == "WedgePart" || cls == "CornerWedgePart" ||
                   cls == "MeshPart" || cls == "TrussPart" || cls == "SpawnLocation" ||
                   cls == "Seat" || cls == "SkateboardPlatform" || cls == "UnionOperation" ||
                   cls == "IntersectOperation" || cls == "NegateOperation";
        }

        private void CollectBlockers(long inst, int depth, EspOffsets off, HashSet<long> skip,
            List<BlockerBox> list, ref int visited)
        {
            if (inst == 0 || depth > MaxWallDepth) return;
            if (visited >= MaxWallNodes || list.Count >= MaxBlockerBoxes) return;
            visited++;
            if (skip.Contains(inst)) return;

            string cls = ClassName(inst, off);
            if (depth > 0 && IsPartClass(cls))
            {
                TryAddBlocker(inst, off, list);
                return;
            }

            List<long> kids = Children(inst, off);
            for (int i = 0; i < kids.Count; i++)
            {
                if (visited >= MaxWallNodes || list.Count >= MaxBlockerBoxes) break;
                CollectBlockers(kids[i], depth + 1, off, skip, list, ref visited);
            }
        }

        private void TryAddBlocker(long inst, EspOffsets off, List<BlockerBox> list)
        {
            if (off.BasePartTransparency != 0 && off.BasePartPrimitive != 0)
            {
                float tr = ReadF32(inst + off.BasePartTransparency);
                if (IsFinite(tr) && tr > 0.5f) return;
            }
            long prim = ReadU64(inst + off.BasePartPrimitive);
            if (prim == 0 || off.PrimitiveSize == 0) return;

            float px, py, pz;
            if (!ReadVec3(prim + off.PrimitivePosition, out px, out py, out pz)) return;
            if (!IsFinite(px) || !IsFinite(py) || !IsFinite(pz)) return;
            if (Math.Abs(px) > 1e7f || Math.Abs(py) > 1e7f || Math.Abs(pz) > 1e7f) return;

            float sx, sy, sz;
            if (!ReadVec3(prim + off.PrimitiveSize, out sx, out sy, out sz)) return;
            if (!IsFinite(sx) || !IsFinite(sy) || !IsFinite(sz)) return;
            if (sx < MinBlockerExtent || sy < MinBlockerExtent || sz < MinBlockerExtent) return;
            if (sx > MaxBlockerExtent || sy > MaxBlockerExtent || sz > MaxBlockerExtent) return;

            if (!ReadBytes(prim + off.PrimitiveRotation, buf36, 36)) return;
            float[] rm = new float[9];
            for (int i = 0; i < 9; i++)
            {
                float v = BitConverter.ToSingle(buf36, i * 4);
                if (!IsFinite(v) || Math.Abs(v) > 1.5f) return;
                rm[i] = v;
            }
            // Reject zeroed or non-orthonormal matrices (uninitialised primitives) so broken
            // geometry never produces phantom walls.
            float c0 = rm[0] * rm[1] + rm[3] * rm[4] + rm[6] * rm[7];
            float c1 = rm[0] * rm[2] + rm[3] * rm[5] + rm[6] * rm[8];
            float c2 = rm[1] * rm[2] + rm[4] * rm[5] + rm[7] * rm[8];
            if (Math.Abs(c0) > 0.1f || Math.Abs(c1) > 0.1f || Math.Abs(c2) > 0.1f) return;
            float n0 = rm[0] * rm[0] + rm[3] * rm[3] + rm[6] * rm[6];
            float n1 = rm[1] * rm[1] + rm[4] * rm[4] + rm[7] * rm[7];
            float n2 = rm[2] * rm[2] + rm[5] * rm[5] + rm[8] * rm[8];
            if (Math.Abs(n0 - 1f) > 0.15f || Math.Abs(n1 - 1f) > 0.15f || Math.Abs(n2 - 1f) > 0.15f) return;

            BlockerBox b = new BlockerBox();
            b.Cx = px; b.Cy = py; b.Cz = pz;
            b.Hx = sx * 0.5f; b.Hy = sy * 0.5f; b.Hz = sz * 0.5f;
            b.M0 = rm[0]; b.M1 = rm[1]; b.M2 = rm[2];
            b.M3 = rm[3]; b.M4 = rm[4]; b.M5 = rm[5];
            b.M6 = rm[6]; b.M7 = rm[7]; b.M8 = rm[8];
            b.Radius = (float)Math.Sqrt(b.Hx * b.Hx + b.Hy * b.Hy + b.Hz * b.Hz);
            list.Add(b);
        }

        private static bool IsSegmentBlocked(List<BlockerBox> boxes, float ax, float ay, float az,
            float bx, float by, float bz)
        {
            for (int i = 0; i < boxes.Count; i++)
            {
                if (SegmentHitsObb(boxes[i], ax, ay, az, bx, by, bz)) return true;
            }
            return false;
        }

        // Segment vs oriented box test, in the box's local frame via the transposed rotation.
        // Returns false when the origin lies inside the box: the camera touching a wall must not
        // hide the entire lobby.
        internal static bool SegmentHitsObb(BlockerBox b, float ax, float ay, float az,
            float bx, float by, float bz)
        {
            float dx = bx - ax;
            float dy = by - ay;
            float dz = bz - az;
            float len2 = dx * dx + dy * dy + dz * dz;
            if (len2 < 1e-8f) return false;

            // Broad phase: distance from the box centre to the segment against the bounding sphere.
            float acx = b.Cx - ax;
            float acy = b.Cy - ay;
            float acz = b.Cz - az;
            float tClosest = (acx * dx + acy * dy + acz * dz) / len2;
            if (tClosest < 0f) tClosest = 0f;
            else if (tClosest > 1f) tClosest = 1f;
            float ccx = acx - dx * tClosest;
            float ccy = acy - dy * tClosest;
            float ccz = acz - dz * tClosest;
            float rr = b.Radius + 0.001f;
            if (ccx * ccx + ccy * ccy + ccz * ccz > rr * rr) return false;

            float wx = ax - b.Cx;
            float wy = ay - b.Cy;
            float wz = az - b.Cz;
            // Columns of the row-major rotation matrix are the local axes in world space.
            float ox = wx * b.M0 + wy * b.M3 + wz * b.M6;
            float oy = wx * b.M1 + wy * b.M4 + wz * b.M7;
            float oz = wx * b.M2 + wy * b.M5 + wz * b.M8;
            float lx = dx * b.M0 + dy * b.M3 + dz * b.M6;
            float ly = dx * b.M1 + dy * b.M4 + dz * b.M7;
            float lz = dx * b.M2 + dy * b.M5 + dz * b.M8;

            float tmin = 0f;
            float tmax = 1f;
            if (!ObbSlab(ox, lx, b.Hx, ref tmin, ref tmax)) return false;
            if (!ObbSlab(oy, ly, b.Hy, ref tmin, ref tmax)) return false;
            if (!ObbSlab(oz, lz, b.Hz, ref tmin, ref tmax)) return false;
            if (tmax < 0f || tmin > 1f) return false;
            if (tmin < 0.0005f) return false;
            return true;
        }

        private static bool ObbSlab(float o, float d, float h, ref float tmin, ref float tmax)
        {
            if (Math.Abs(d) < 1e-7f)
            {
                return o >= -h && o <= h;
            }
            float t1 = (-h - o) / d;
            float t2 = (h - o) / d;
            if (t1 > t2)
            {
                float tmp = t1;
                t1 = t2;
                t2 = tmp;
            }
            if (t1 > tmin) tmin = t1;
            if (t2 < tmax) tmax = t2;
            return tmin <= tmax;
        }

        // Re-walks the Players service and refreshes the cheap roster fields (name, display name,
        // team) for every Player node. Existing cached entries keep their resolved character
        // handles so a refresh does not force a Model tree walk for everyone.
        private void RefreshRoster(EspOffsets off, int now)
        {
            List<long> playerList = Children(boundPlayers, off);
            List<CachedPlayer> next = new List<CachedPlayer>(playerList.Count);
            for (int i = 0; i < playerList.Count; i++)
            {
                long p = playerList[i];
                if (ClassName(p, off) != "Player") continue;

                CachedPlayer cp = null;
                for (int j = 0; j < cachedPlayers.Count; j++)
                {
                    if (cachedPlayers[j].Player == p) { cp = cachedPlayers[j]; break; }
                }
                if (cp == null)
                {
                    cp = new CachedPlayer();
                    cp.Player = p;
                    cp.NextResolveAt = 0;
                }

                string name = NameOf(p, off);
                if (name.Length == 0) name = ReadStdString(p + off.PlayerDisplayName);
                if (name == null) name = "";
                string display = ReadStdString(p + off.PlayerDisplayName);
                if (string.IsNullOrEmpty(display)) display = name;

                cp.IsLocal = (p == boundLocalPlayer);
                cp.Name = name;
                cp.DisplayName = display;
                cp.Team = ReadI32(p + off.PlayerTeamColor);
                cp.TeamPtr = off.PlayerTeam != 0 ? ReadU64(p + off.PlayerTeam) : 0;
                next.Add(cp);
            }
            cachedPlayers.Clear();
            cachedPlayers.AddRange(next);
            nextRosterAt = unchecked(now + RosterRefreshMs);
        }

        // Locates Humanoid, HumanoidRootPart and the BasePart primitive for one character model.
        // Runs only on roster add, model change, periodic refresh, or a failed structure read.
        private bool ResolveCharacter(CachedPlayer cp, long model, EspOffsets off, int now)
        {
            cp.Model = model;
            cp.Humanoid = 0;
            cp.RootPart = 0;
            cp.Primitive = 0;
            cp.StructureValid = false;
            if (model == 0) return false;

            long hum = 0;
            long hrp = 0;
            List<long> kids = Children(model, off);
            for (int k = 0; k < kids.Count; k++)
            {
                long c = kids[k];
                string cls = ClassName(c, off);
                if (cls == "Humanoid")
                {
                    if (hum == 0) hum = c;
                }
                else if (hrp == 0 && (cls == "Part" || cls == "MeshPart" || cls == "WedgePart"))
                {
                    if (NameOf(c, off) == "HumanoidRootPart") hrp = c;
                }
                if (hum != 0 && hrp != 0) break;
            }
            if (hrp == 0 && hum != 0) hrp = ReadU64(hum + off.HumanoidRootPartRef);
            if (hum == 0 || hrp == 0)
            {
                cp.NextResolveAt = unchecked(now + ResolveRetryMs);
                return false;
            }

            float maxHp = ReadF32(hum + off.HumanoidMaxHealth);
            if (!(maxHp > 0f) || float.IsNaN(maxHp) || float.IsInfinity(maxHp)) maxHp = 100f;

            long prim = ReadU64(hrp + off.BasePartPrimitive);
            if (prim == 0)
            {
                cp.NextResolveAt = unchecked(now + ResolveRetryMs);
                return false;
            }

            cp.Humanoid = hum;
            cp.RootPart = hrp;
            cp.Primitive = prim;
            cp.MaxHealth = maxHp;
            cp.StructureValid = true;
            cp.NextResolveAt = unchecked(now + StructureRefreshMs);
            return true;
        }

        private static bool IsSelected(string selectedPlayers, string name)
        {
            if (string.IsNullOrEmpty(selectedPlayers) || string.IsNullOrEmpty(name)) return false;
            return selectedPlayers.IndexOf("|" + name + "|", StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private static int CompareByDistanceDescending(EspEntity a, EspEntity b)
        {
            if (a.Distance < b.Distance) return 1;
            if (a.Distance > b.Distance) return -1;
            return 0;
        }

        // Resolves the DataModel and its services once per second (or on demand) so per-frame work
        // stays on Players and characters instead of walking the whole instance tree.
        private bool Bind(EspOffsets off, int now)
        {
            if (boundDataModel != 0 && unchecked(now - nextBindAt) < 0) return true;
            nextBindAt = unchecked(now + 1000);

            long fdm = ReadU64(moduleBase + off.FakeDataModelPointer);
            if (fdm == 0) return false;
            long dm = ReadU64(fdm + off.FakeDataModelToDataModel);
            if (dm == 0) return false;

            long ws = ReadU64(dm + off.DataModelWorkspace);
            if (ws == 0 || ClassName(ws, off) != "Workspace") ws = FindChildByClass(dm, "Workspace", off);
            if (ws == 0) return false;

            long players = FindChildByClass(dm, "Players", off);
            if (players == 0) return false;

            long ve = ReadU64(moduleBase + off.VisualEnginePointer);
            long cam = ReadU64(ws + off.WorkspaceCurrentCamera);
            long lp = ReadU64(players + off.PlayersLocalPlayer);
            if (ve == 0 || cam == 0) return false;

            bool playersChanged = boundPlayers != 0 && boundPlayers != players;
            boundDataModel = dm;
            boundWorkspace = ws;
            boundPlayers = players;
            boundLocalPlayer = lp;
            boundVisualEngine = ve;
            boundCamera = cam;
            boundAt = now;
            // A different Players service means the cached Player pointers belong to an old
            // DataModel (rejoin / server hop): drop them so the roster is rebuilt immediately.
            if (playersChanged)
            {
                cachedPlayers.Clear();
                nextRosterAt = 0;
            }
            return true;
        }

        // ---------------------------------------------------------------- memory read primitives

        private bool ReadBytes(long addr, byte[] buf, int len)
        {
            if (processHandle == IntPtr.Zero || addr < 0x10000) return false;
            IntPtr got;
            if (!ReadProcessMemory(processHandle, new IntPtr(addr), buf, len, out got)) return false;
            return got.ToInt64() == len;
        }

        private long ReadU64(long addr)
        {
            if (!ReadBytes(addr, buf8, 8)) return 0;
            return unchecked((long)BitConverter.ToUInt64(buf8, 0));
        }

        private long ReadPtr(long addr)
        {
            return ReadU64(addr);
        }

        private int ReadI32(long addr)
        {
            if (!ReadBytes(addr, buf4, 4)) return 0;
            return BitConverter.ToInt32(buf4, 0);
        }

        private float ReadF32(long addr)
        {
            if (!ReadBytes(addr, buf4, 4)) return 0f;
            return BitConverter.ToSingle(buf4, 0);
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

        // MSVC x64 std::string: 16-byte inline buffer, size at +16, capacity at +24.
        private string ReadStdString(long addr)
        {
            if (!ReadBytes(addr, buf32, 32)) return null;
            ulong size = BitConverter.ToUInt64(buf32, 16);
            if (size > (ulong)MaxStringChars) return null;
            if (size == 0) return "";
            if (size < 16) return Encoding.UTF8.GetString(buf32, 0, (int)size);
            ulong ptr = BitConverter.ToUInt64(buf32, 0);
            if (ptr < 0x10000) return null;
            byte[] chars = new byte[(int)size];
            if (!ReadBytes((long)ptr, chars, (int)size)) return null;
            return Encoding.UTF8.GetString(chars);
        }

        private string NameOf(long inst, EspOffsets off)
        {
            if (inst == 0) return "";
            if (off.InstanceNameContainer != 0)
            {
                long container = ReadPtr(inst + off.InstanceNameContainer);
                if (container != 0)
                {
                    string s = ReadStdString(container);
                    if (s != null) return s;
                }
            }
            long old = ReadPtr(inst);
            if (old != 0)
            {
                string s2 = ReadStdString(old);
                if (s2 != null) return s2;
            }
            return "";
        }

        private string ClassName(long inst, EspOffsets off)
        {
            if (inst == 0) return "";
            long desc = ReadPtr(inst + off.InstanceClassDescriptor);
            if (desc == 0) return "";
            long cn = ReadPtr(desc + off.ClassDescriptorClassName);
            if (cn == 0) return "";
            string s = ReadStdString(cn);
            return s ?? "";
        }

        // Instance -> ChildrenStart points to the std::vector object: begin at +0, end at
        // ChildrenEnd (0x8). Each 16-byte entry has the child pointer first.
        private List<long> Children(long inst, EspOffsets off)
        {
            List<long> res = new List<long>();
            if (inst == 0) return res;
            long vec = ReadPtr(inst + off.InstanceChildrenStart);
            if (vec == 0) return res;
            long begin = ReadPtr(vec);
            long end = ReadPtr(vec + off.InstanceChildrenEnd);
            if (begin == 0 || end <= begin) return res;
            long span = end - begin;
            if (span > MaxChildrenBytes) return res;
            int n = (int)(span / 16);
            if (n <= 0) return res;
            byte[] raw = new byte[n * 16];
            if (!ReadBytes(begin, raw, raw.Length)) return res;
            res.Capacity = n;
            for (int i = 0; i < n; i++)
            {
                long c = BitConverter.ToInt64(raw, i * 16);
                if (c != 0) res.Add(c);
            }
            return res;
        }

        private long FindChildByClass(long inst, string cls, EspOffsets off)
        {
            List<long> kids = Children(inst, off);
            for (int i = 0; i < kids.Count; i++)
            {
                if (ClassName(kids[i], off) == cls) return kids[i];
            }
            return 0;
        }

        // Row-major 4x4 transform as stored by VisualEngine, screen Y flipped for WinForms.
        internal static bool WorldToScreen(float[] m, float x, float y, float z, float sw, float sh, out float sx, out float sy)
        {
            float tw = m[12] * x + m[13] * y + m[14] * z + m[15];
            if (tw <= 0.001f)
            {
                sx = 0f;
                sy = 0f;
                return false;
            }
            float tx = m[0] * x + m[1] * y + m[2] * z + m[3];
            float ty = m[4] * x + m[5] * y + m[6] * z + m[7];
            float inv = 1f / tw;
            sx = (sw * 0.5f) * (tx * inv + 1f);
            sy = (sh * 0.5f) * (1f - ty * inv);
            if (!IsFinite(sx) || !IsFinite(sy)) return false;
            return true;
        }

        internal static bool IsFinite(float v)
        {
            return !float.IsNaN(v) && !float.IsInfinity(v);
        }
    }
}
