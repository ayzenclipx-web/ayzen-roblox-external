using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;

namespace RobloxExternalAimbot
{
    internal sealed class Settings
    {
        public int FovRadius = 140;
        public double Smoothing = 1.25;
        public int MaxStep = 80;
        public int LoopDelayMs = 2;
        public bool EspAimEnabled = true;
        public bool AimAtHead = false;
        public string Activation = "RMB";
        public bool AimOnlyInRoblox = true;
        public bool ShowHud = true;
        public bool EspEnabled = true;
        public bool EspShowBox = true;
        public bool EspShowName = true;
        public bool EspShowDistance = true;
        public bool EspShowHealth = true;
        public bool EspShowLines = true;
        public bool EspShowSelf = false;
        public int EspMaxDistance = 1000;
        public double EspBoxHeight = 5.6;
        public bool EspOnlySelected = false;
        public bool EspExcludeTeam = true;
        public string EspSelectedPlayers = "";
        public bool FlyEnabled = true;
        public double FlySpeed = 120.0;
        public string PauseKey = "F1";
        public string FlyToggleKey = "F2";
        public string FlyStopKey = "ESC";
        public string FlyForwardKey = "Z";
        public string FlyBackKey = "S";
        public string FlyLeftKey = "Q";
        public string FlyRightKey = "D";
        public string FlyUpKey = "SPACE";
        public string FlyDownKey = "CTRL";
        public string TeleportKey = "F3";
        // UI language catalogue code: FR, EN, ZH, HI, ES, AR, BN, PT, RU, UR.
        public string Language = "FR";
        public bool TriggerEnabled = false;
        public int TriggerFov = 35;
        public int TriggerDelayMs = 80;
        public int TriggerHoldMs = 40;
        public int TriggerCooldownMs = 120;
        public bool TriggerAtHead = false;
        public string TriggerKey = "ALWAYS";
        public bool WallCheck = false;
        public bool RageEnabled = false;
        public int RageFov = 220;
        public string RageKey = "ALWAYS";
        public bool RageAtHead = true;
        public string RagePriority = "CROSSHAIR";
        public int RagePredictionMs = 0;
        public bool RageAutoFire = true;
        public int RageFireIntervalMs = 60;
        public bool RageTeleport = true;
        public double RageTeleportDistance = 3.0;
        public bool SilentAim = false;
        public bool ShowFovCircle = true;
        public int SilentFov = 160;
        public string SilentKey = "ALWAYS";
        public bool SilentAtHead = false;
        public string SilentPriority = "CROSSHAIR";
        public bool SilentWallCheck = false;
        public bool SilentAutoFire = true;
        public int SilentHoldMs = 30;
        public int SilentCooldownMs = 60;
        public bool SilentShowFov = true;
        public bool CurveEnabled = true;
        public int CurveBend = 55;
        public int CurveSpeedMs = 240;
        public string CurveStyle = "ARC";
        public bool Streamproof = false;

        public Settings Clone()
        {
            Settings c = new Settings();
            c.FovRadius = FovRadius;
            c.Smoothing = Smoothing;
            c.MaxStep = MaxStep;
            c.LoopDelayMs = LoopDelayMs;
            c.EspAimEnabled = EspAimEnabled;
            c.AimAtHead = AimAtHead;
            c.Activation = Activation;
            c.AimOnlyInRoblox = AimOnlyInRoblox;
            c.ShowHud = ShowHud;
            c.EspEnabled = EspEnabled;
            c.EspShowBox = EspShowBox;
            c.EspShowName = EspShowName;
            c.EspShowDistance = EspShowDistance;
            c.EspShowHealth = EspShowHealth;
            c.EspShowLines = EspShowLines;
            c.EspShowSelf = EspShowSelf;
            c.EspMaxDistance = EspMaxDistance;
            c.EspBoxHeight = EspBoxHeight;
            c.EspOnlySelected = EspOnlySelected;
            c.EspExcludeTeam = EspExcludeTeam;
            c.EspSelectedPlayers = EspSelectedPlayers;
            c.FlyEnabled = FlyEnabled;
            c.FlySpeed = FlySpeed;
            c.PauseKey = PauseKey;
            c.FlyToggleKey = FlyToggleKey;
            c.FlyStopKey = FlyStopKey;
            c.FlyForwardKey = FlyForwardKey;
            c.FlyBackKey = FlyBackKey;
            c.FlyLeftKey = FlyLeftKey;
            c.FlyRightKey = FlyRightKey;
            c.FlyUpKey = FlyUpKey;
            c.FlyDownKey = FlyDownKey;
            c.TeleportKey = TeleportKey;
            c.Language = Language;
            c.TriggerEnabled = TriggerEnabled;
            c.TriggerFov = TriggerFov;
            c.TriggerDelayMs = TriggerDelayMs;
            c.TriggerHoldMs = TriggerHoldMs;
            c.TriggerCooldownMs = TriggerCooldownMs;
            c.TriggerAtHead = TriggerAtHead;
            c.TriggerKey = TriggerKey;
            c.WallCheck = WallCheck;
            c.RageEnabled = RageEnabled;
            c.RageFov = RageFov;
            c.RageKey = RageKey;
            c.RageAtHead = RageAtHead;
            c.RagePriority = RagePriority;
            c.RagePredictionMs = RagePredictionMs;
            c.RageAutoFire = RageAutoFire;
            c.RageFireIntervalMs = RageFireIntervalMs;
            c.RageTeleport = RageTeleport;
            c.RageTeleportDistance = RageTeleportDistance;
            c.SilentAim = SilentAim;
            c.ShowFovCircle = ShowFovCircle;
            c.SilentFov = SilentFov;
            c.SilentKey = SilentKey;
            c.SilentAtHead = SilentAtHead;
            c.SilentPriority = SilentPriority;
            c.SilentWallCheck = SilentWallCheck;
            c.SilentAutoFire = SilentAutoFire;
            c.SilentHoldMs = SilentHoldMs;
            c.SilentCooldownMs = SilentCooldownMs;
            c.SilentShowFov = SilentShowFov;
            c.CurveEnabled = CurveEnabled;
            c.CurveBend = CurveBend;
            c.CurveSpeedMs = CurveSpeedMs;
            c.CurveStyle = CurveStyle;
            c.Streamproof = Streamproof;
            return c;
        }

        public static Settings Load(string path)
        {
            Settings s = new Settings();
            if (!File.Exists(path)) return s;

            string[] lines = File.ReadAllLines(path, Encoding.UTF8);
            foreach (string raw in lines)
            {
                string line = raw.Trim();
                if (line.Length == 0) continue;
                if (line[0] == '#' || line[0] == ';' || line[0] == '[') continue;

                int eq = line.IndexOf('=');
                if (eq <= 0) continue;

                string key = line.Substring(0, eq).Trim().ToLowerInvariant();
                string val = line.Substring(eq + 1).Trim();
                int cut = val.IndexOfAny(new char[] { ';', '#' });
                if (cut >= 0) val = val.Substring(0, cut).Trim();
                if (val.Length == 0) continue;

                switch (key)
                {
                    case "fovradius":
                        s.FovRadius = Clamp(ParseInt(val, s.FovRadius), 20, 1000);
                        break;
                    case "smoothing":
                        s.Smoothing = ClampDouble(ParseDouble(val, s.Smoothing), 1.0, 50.0);
                        break;
                    case "maxstep":
                        s.MaxStep = Clamp(ParseInt(val, s.MaxStep), 1, 500);
                        break;
                    case "loopdelayms":
                        s.LoopDelayMs = Clamp(ParseInt(val, s.LoopDelayMs), 1, 50);
                        break;
                    case "espaimenabled":
                        s.EspAimEnabled = ParseBool(val, s.EspAimEnabled);
                        break;
                    case "aimathead":
                        s.AimAtHead = ParseBool(val, s.AimAtHead);
                        break;
                    case "activation":
                        s.Activation = val;
                        break;
                    case "aimonlyinroblox":
                        s.AimOnlyInRoblox = ParseBool(val, s.AimOnlyInRoblox);
                        break;
                    case "showhud":
                        s.ShowHud = ParseBool(val, s.ShowHud);
                        break;
                    case "silentaim":
                    case "silentenabled":
                        s.SilentAim = ParseBool(val, s.SilentAim);
                        break;
                    case "showfovcircle":
                        s.ShowFovCircle = ParseBool(val, s.ShowFovCircle);
                        break;
                    case "silentfov":
                        s.SilentFov = Clamp(ParseInt(val, s.SilentFov), 10, 1000);
                        break;
                    case "silentkey":
                        s.SilentKey = NormalizeTriggerKey(val);
                        break;
                    case "silentathead":
                        s.SilentAtHead = ParseBool(val, s.SilentAtHead);
                        break;
                    case "silentpriority":
                        s.SilentPriority = NormalizeRagePriority(val);
                        break;
                    case "silentwallcheck":
                        s.SilentWallCheck = ParseBool(val, s.SilentWallCheck);
                        break;
                    case "silentautofire":
                        s.SilentAutoFire = ParseBool(val, s.SilentAutoFire);
                        break;
                    case "silentholdms":
                        s.SilentHoldMs = Clamp(ParseInt(val, s.SilentHoldMs), 5, 500);
                        break;
                    case "silentcooldownms":
                        s.SilentCooldownMs = Clamp(ParseInt(val, s.SilentCooldownMs), 10, 2000);
                        break;
                    case "silentshowfov":
                        s.SilentShowFov = ParseBool(val, s.SilentShowFov);
                        break;
                    case "curveenabled":
                        s.CurveEnabled = ParseBool(val, s.CurveEnabled);
                        break;
                    case "curvebend":
                        s.CurveBend = Clamp(ParseInt(val, s.CurveBend), 0, 100);
                        break;
                    case "curvespeedms":
                        s.CurveSpeedMs = Clamp(ParseInt(val, s.CurveSpeedMs), 60, 800);
                        break;
                    case "curvestyle":
                        s.CurveStyle = NormalizeCurveStyle(val);
                        break;
                    case "espenabled":
                        s.EspEnabled = ParseBool(val, s.EspEnabled);
                        break;
                    case "espshowbox":
                        s.EspShowBox = ParseBool(val, s.EspShowBox);
                        break;
                    case "espshowname":
                        s.EspShowName = ParseBool(val, s.EspShowName);
                        break;
                    case "espshowdistance":
                        s.EspShowDistance = ParseBool(val, s.EspShowDistance);
                        break;
                    case "espshowhealth":
                        s.EspShowHealth = ParseBool(val, s.EspShowHealth);
                        break;
                    case "espshowlines":
                        s.EspShowLines = ParseBool(val, s.EspShowLines);
                        break;
                    case "espshowself":
                        s.EspShowSelf = ParseBool(val, s.EspShowSelf);
                        break;
                    case "espmaxdistance":
                        s.EspMaxDistance = Clamp(ParseInt(val, s.EspMaxDistance), 50, 2000);
                        break;
                    case "espboxheight":
                        s.EspBoxHeight = ClampDouble(ParseDouble(val, s.EspBoxHeight), 3.0, 10.0);
                        break;
                    case "esponlyselected":
                        s.EspOnlySelected = ParseBool(val, s.EspOnlySelected);
                        break;
                    case "espexcludeteam":
                        s.EspExcludeTeam = ParseBool(val, s.EspExcludeTeam);
                        break;
                    case "espselectedplayers":
                        s.EspSelectedPlayers = NormalizeSelectedPlayers(val);
                        break;
                    case "flyenabled":
                        s.FlyEnabled = ParseBool(val, s.FlyEnabled);
                        break;
                    case "flyspeed":
                        s.FlySpeed = ClampDouble(ParseDouble(val, s.FlySpeed), 10.0, 500.0);
                        break;
                    case "pausekey":
                        s.PauseKey = KeyNames.Normalize(val, s.PauseKey);
                        break;
                    case "flytogglekey":
                        s.FlyToggleKey = KeyNames.Normalize(val, s.FlyToggleKey);
                        break;
                    case "flystopkey":
                        s.FlyStopKey = KeyNames.Normalize(val, s.FlyStopKey);
                        break;
                    case "flyforwardkey":
                        s.FlyForwardKey = KeyNames.Normalize(val, s.FlyForwardKey);
                        break;
                    case "flybackkey":
                        s.FlyBackKey = KeyNames.Normalize(val, s.FlyBackKey);
                        break;
                    case "flyleftkey":
                        s.FlyLeftKey = KeyNames.Normalize(val, s.FlyLeftKey);
                        break;
                    case "flyrightkey":
                        s.FlyRightKey = KeyNames.Normalize(val, s.FlyRightKey);
                        break;
                    case "flyupkey":
                        s.FlyUpKey = KeyNames.Normalize(val, s.FlyUpKey);
                        break;
                    case "flydownkey":
                        s.FlyDownKey = KeyNames.Normalize(val, s.FlyDownKey);
                        break;
                    case "teleportkey":
                        s.TeleportKey = KeyNames.Normalize(val, s.TeleportKey);
                        break;
                    case "triggerenabled":
                        s.TriggerEnabled = ParseBool(val, s.TriggerEnabled);
                        break;
                    case "triggerfov":
                        s.TriggerFov = Clamp(ParseInt(val, s.TriggerFov), 5, 400);
                        break;
                    case "triggerdelayms":
                        s.TriggerDelayMs = Clamp(ParseInt(val, s.TriggerDelayMs), 0, 1500);
                        break;
                    case "triggerholdms":
                        s.TriggerHoldMs = Clamp(ParseInt(val, s.TriggerHoldMs), 10, 500);
                        break;
                    case "triggercooldownms":
                        s.TriggerCooldownMs = Clamp(ParseInt(val, s.TriggerCooldownMs), 20, 2000);
                        break;
                    case "triggerathead":
                        s.TriggerAtHead = ParseBool(val, s.TriggerAtHead);
                        break;
                    case "triggerkey":
                        s.TriggerKey = NormalizeTriggerKey(val);
                        break;
                    case "wallcheck":
                        s.WallCheck = ParseBool(val, s.WallCheck);
                        break;
                    case "rageenabled":
                        s.RageEnabled = ParseBool(val, s.RageEnabled);
                        break;
                    case "ragefov":
                        s.RageFov = Clamp(ParseInt(val, s.RageFov), 20, 1000);
                        break;
                    case "ragekey":
                        s.RageKey = NormalizeTriggerKey(val);
                        break;
                    case "rageathead":
                        s.RageAtHead = ParseBool(val, s.RageAtHead);
                        break;
                    case "ragepriority":
                        s.RagePriority = NormalizeRagePriority(val);
                        break;
                    case "ragepredictionms":
                        s.RagePredictionMs = Clamp(ParseInt(val, s.RagePredictionMs), 0, 300);
                        break;
                    case "rageautofire":
                        s.RageAutoFire = ParseBool(val, s.RageAutoFire);
                        break;
                    case "ragefireintervalms":
                        s.RageFireIntervalMs = Clamp(ParseInt(val, s.RageFireIntervalMs), 20, 500);
                        break;
                    case "rageteleport":
                        s.RageTeleport = ParseBool(val, s.RageTeleport);
                        break;
                    case "rageteleportdistance":
                        s.RageTeleportDistance = ClampDouble(ParseDouble(val, s.RageTeleportDistance), 1.5, 10.0);
                        break;
                    case "streamproof":
                        s.Streamproof = ParseBool(val, s.Streamproof);
                        break;
                    case "language":
                        s.Language = NormalizeLanguage(val);
                        break;
                }
            }
            return s;
        }

        public static void Save(string path, Settings s)
        {
            StringBuilder sb = new StringBuilder();
            sb.AppendLine("# Ayzen External - configuration");
            sb.AppendLine("# Genere par l'interface (bouton Enregistrer / Recharger a chaud).");
            sb.AppendLine("# Aimbot base uniquement sur l'ESP memoire (aucune IA, aucune capture d'ecran).");
            sb.AppendLine();
            sb.AppendLine("[Language]");
            sb.AppendLine("Language=" + NormalizeLanguage(s.Language));
            sb.AppendLine();
            sb.AppendLine("[Aimbot]");
            sb.AppendLine("FovRadius=" + s.FovRadius.ToString(CultureInfo.InvariantCulture));
            sb.AppendLine("Smoothing=" + s.Smoothing.ToString("0.0##", CultureInfo.InvariantCulture));
            sb.AppendLine("MaxStep=" + s.MaxStep.ToString(CultureInfo.InvariantCulture));
            sb.AppendLine("LoopDelayMs=" + s.LoopDelayMs.ToString(CultureInfo.InvariantCulture));
            sb.AppendLine("EspAimEnabled=" + (s.EspAimEnabled ? "true" : "false"));
            sb.AppendLine("AimAtHead=" + (s.AimAtHead ? "true" : "false"));
            sb.AppendLine("WallCheck=" + (s.WallCheck ? "true" : "false"));
            sb.AppendLine("ShowHud=" + (s.ShowHud ? "true" : "false"));
            sb.AppendLine("SilentAim=" + (s.SilentAim ? "true" : "false"));
            sb.AppendLine("ShowFovCircle=" + (s.ShowFovCircle ? "true" : "false"));
            sb.AppendLine("Streamproof=" + (s.Streamproof ? "true" : "false"));
            sb.AppendLine();
            sb.AppendLine("[Activation]");
            sb.AppendLine("Activation=" + s.Activation);
            sb.AppendLine("AimOnlyInRoblox=" + (s.AimOnlyInRoblox ? "true" : "false"));
            sb.AppendLine();
            sb.AppendLine("[Trigger]");
            sb.AppendLine("TriggerEnabled=" + (s.TriggerEnabled ? "true" : "false"));
            sb.AppendLine("TriggerFov=" + s.TriggerFov.ToString(CultureInfo.InvariantCulture));
            sb.AppendLine("TriggerDelayMs=" + s.TriggerDelayMs.ToString(CultureInfo.InvariantCulture));
            sb.AppendLine("TriggerHoldMs=" + s.TriggerHoldMs.ToString(CultureInfo.InvariantCulture));
            sb.AppendLine("TriggerCooldownMs=" + s.TriggerCooldownMs.ToString(CultureInfo.InvariantCulture));
            sb.AppendLine("TriggerAtHead=" + (s.TriggerAtHead ? "true" : "false"));
            sb.AppendLine("TriggerKey=" + NormalizeTriggerKey(s.TriggerKey));
            sb.AppendLine();
            sb.AppendLine("[Ragebot]");
            sb.AppendLine("RageEnabled=" + (s.RageEnabled ? "true" : "false"));
            sb.AppendLine("RageFov=" + s.RageFov.ToString(CultureInfo.InvariantCulture));
            sb.AppendLine("RageKey=" + NormalizeTriggerKey(s.RageKey));
            sb.AppendLine("RageAtHead=" + (s.RageAtHead ? "true" : "false"));
            sb.AppendLine("RagePriority=" + NormalizeRagePriority(s.RagePriority));
            sb.AppendLine("RagePredictionMs=" + s.RagePredictionMs.ToString(CultureInfo.InvariantCulture));
            sb.AppendLine("RageAutoFire=" + (s.RageAutoFire ? "true" : "false"));
            sb.AppendLine("RageFireIntervalMs=" + s.RageFireIntervalMs.ToString(CultureInfo.InvariantCulture));
            sb.AppendLine("RageTeleport=" + (s.RageTeleport ? "true" : "false"));
            sb.AppendLine("RageTeleportDistance=" + s.RageTeleportDistance.ToString("0.0##", CultureInfo.InvariantCulture));
            sb.AppendLine();
            sb.AppendLine("[Silent]");
            sb.AppendLine("SilentEnabled=" + (s.SilentAim ? "true" : "false"));
            sb.AppendLine("SilentFov=" + s.SilentFov.ToString(CultureInfo.InvariantCulture));
            sb.AppendLine("SilentKey=" + NormalizeTriggerKey(s.SilentKey));
            sb.AppendLine("SilentAtHead=" + (s.SilentAtHead ? "true" : "false"));
            sb.AppendLine("SilentPriority=" + NormalizeRagePriority(s.SilentPriority));
            sb.AppendLine("SilentWallCheck=" + (s.SilentWallCheck ? "true" : "false"));
            sb.AppendLine("SilentAutoFire=" + (s.SilentAutoFire ? "true" : "false"));
            sb.AppendLine("SilentHoldMs=" + s.SilentHoldMs.ToString(CultureInfo.InvariantCulture));
            sb.AppendLine("SilentCooldownMs=" + s.SilentCooldownMs.ToString(CultureInfo.InvariantCulture));
            sb.AppendLine("SilentShowFov=" + (s.SilentShowFov ? "true" : "false"));
            sb.AppendLine("CurveEnabled=" + (s.CurveEnabled ? "true" : "false"));
            sb.AppendLine("CurveBend=" + s.CurveBend.ToString(CultureInfo.InvariantCulture));
            sb.AppendLine("CurveSpeedMs=" + s.CurveSpeedMs.ToString(CultureInfo.InvariantCulture));
            sb.AppendLine("CurveStyle=" + NormalizeCurveStyle(s.CurveStyle));
            sb.AppendLine();
            sb.AppendLine("[ESP]");
            sb.AppendLine("EspEnabled=" + (s.EspEnabled ? "true" : "false"));
            sb.AppendLine("EspShowBox=" + (s.EspShowBox ? "true" : "false"));
            sb.AppendLine("EspShowName=" + (s.EspShowName ? "true" : "false"));
            sb.AppendLine("EspShowDistance=" + (s.EspShowDistance ? "true" : "false"));
            sb.AppendLine("EspShowHealth=" + (s.EspShowHealth ? "true" : "false"));
            sb.AppendLine("EspShowLines=" + (s.EspShowLines ? "true" : "false"));
            sb.AppendLine("EspShowSelf=" + (s.EspShowSelf ? "true" : "false"));
            sb.AppendLine("EspMaxDistance=" + s.EspMaxDistance.ToString(CultureInfo.InvariantCulture));
            sb.AppendLine("EspBoxHeight=" + s.EspBoxHeight.ToString("0.0##", CultureInfo.InvariantCulture));
            sb.AppendLine("EspOnlySelected=" + (s.EspOnlySelected ? "true" : "false"));
            sb.AppendLine("EspExcludeTeam=" + (s.EspExcludeTeam ? "true" : "false"));
            sb.AppendLine("EspSelectedPlayers=" + NormalizeSelectedPlayers(s.EspSelectedPlayers));
            sb.AppendLine();
            sb.AppendLine("[Fly]");
            sb.AppendLine("FlyEnabled=" + (s.FlyEnabled ? "true" : "false"));
            sb.AppendLine("FlySpeed=" + s.FlySpeed.ToString("0.0##", CultureInfo.InvariantCulture));
            sb.AppendLine();
            sb.AppendLine("[Keybinds]");
            sb.AppendLine("PauseKey=" + KeyNames.Normalize(s.PauseKey, "F1"));
            sb.AppendLine("FlyToggleKey=" + KeyNames.Normalize(s.FlyToggleKey, "F2"));
            sb.AppendLine("FlyStopKey=" + KeyNames.Normalize(s.FlyStopKey, "ESC"));
            sb.AppendLine("FlyForwardKey=" + KeyNames.Normalize(s.FlyForwardKey, "Z"));
            sb.AppendLine("FlyBackKey=" + KeyNames.Normalize(s.FlyBackKey, "S"));
            sb.AppendLine("FlyLeftKey=" + KeyNames.Normalize(s.FlyLeftKey, "Q"));
            sb.AppendLine("FlyRightKey=" + KeyNames.Normalize(s.FlyRightKey, "D"));
            sb.AppendLine("FlyUpKey=" + KeyNames.Normalize(s.FlyUpKey, "SPACE"));
            sb.AppendLine("FlyDownKey=" + KeyNames.Normalize(s.FlyDownKey, "CTRL"));
            sb.AppendLine("TeleportKey=" + KeyNames.Normalize(s.TeleportKey, "F3"));
            File.WriteAllText(path, sb.ToString(), new UTF8Encoding(false));
        }

        // Language catalogue codes accepted from config (code, French or native name).
        public static string NormalizeLanguage(string raw)
        {
            if (string.IsNullOrEmpty(raw)) return "FR";
            string t = raw.Trim().ToUpperInvariant();
            if (t == "FR" || t == "FRA" || t == "FRENCH" || t == "FRANCAIS" || t == "FRANÇAIS" || t == "FRANçAIS") return "FR";
            if (t == "EN" || t == "ENG" || t == "ENGLISH" || t == "ANGLAIS") return "EN";
            if (t == "ZH" || t == "ZHO" || t == "CN" || t == "CHINESE" || t == "MANDARIN" || t == "CHINOIS") return "ZH";
            if (t == "HI" || t == "HIN" || t == "HINDI") return "HI";
            if (t == "ES" || t == "SPA" || t == "SPANISH" || t == "ESPAGNOL" || t == "ESPAÑOL") return "ES";
            if (t == "AR" || t == "ARA" || t == "ARABIC" || t == "ARABE" || t == "ARABE") return "AR";
            if (t == "BN" || t == "BEN" || t == "BENGALI") return "BN";
            if (t == "PT" || t == "POR" || t == "PORTUGUESE" || t == "PORTUGAIS" || t == "PORTUGUÊS") return "PT";
            if (t == "RU" || t == "RUS" || t == "RUSSIAN" || t == "RUSSE" || t == "РУССКИЙ") return "RU";
            if (t == "UR" || t == "URD" || t == "URDU" || t == "OURDOU") return "UR";
            return "FR";
        }

        // Trigger activation accepts ALWAYS (auto-fire while enabled) or any key from KeyNames.
        public static string NormalizeTriggerKey(string raw)
        {
            if (string.IsNullOrEmpty(raw)) return "ALWAYS";
            string t = raw.Trim().ToUpperInvariant();
            if (t == "ALWAYS" || t == "TOUJOURS") return "ALWAYS";
            KeyDef def;
            if (KeyNames.TryResolve(raw, out def)) return def.Key;
            return "ALWAYS";
        }

        // Rage target priority: CROSSHAIR (closest to the crosshair), DISTANCE (nearest player),
        // HEALTH (lowest remaining HP, crosshair as tie-breaker).
        public static string NormalizeRagePriority(string raw)
        {
            if (string.IsNullOrEmpty(raw)) return "CROSSHAIR";
            string t = raw.Trim().ToUpperInvariant();
            if (t == "DISTANCE" || t == "DIST" || t == "NEAREST" || t == "PROCHE") return "DISTANCE";
            if (t == "HEALTH" || t == "HP" || t == "VIE" || t == "LOWHP") return "HEALTH";
            if (t == "CROSSHAIR" || t == "FOV" || t == "VISEUR" || t == "ANGLE") return "CROSSHAIR";
            return "CROSSHAIR";
        }

        // Bullet curve style: ARC (single upward bow), WAVE (S-curve), SPIRAL (loop).
        public static string NormalizeCurveStyle(string raw)
        {
            if (string.IsNullOrEmpty(raw)) return BulletCurve.StyleArc;
            string t = raw.Trim().ToUpperInvariant();
            if (t == "WAVE" || t == "S" || t == "ONDE" || t == "SINUS" || t == "SINUSOIDAL") return BulletCurve.StyleWave;
            if (t == "SPIRAL" || t == "LOOP" || t == "SPIRALE" || t == "BOUCLE") return BulletCurve.StyleSpiral;
            return BulletCurve.StyleArc;
        }

        // Player names are unique usernames (alphanumeric/underscore), stored as |name|name|.
        public static string NormalizeSelectedPlayers(string raw)
        {
            if (string.IsNullOrEmpty(raw)) return "";
            string[] parts = raw.Split(new char[] { '|', ',', ';' }, StringSplitOptions.RemoveEmptyEntries);
            List<string> names = new List<string>();
            for (int i = 0; i < parts.Length; i++)
            {
                string n = parts[i].Trim();
                if (n.Length == 0) continue;
                bool seen = false;
                for (int k = 0; k < names.Count; k++)
                {
                    if (string.Equals(names[k], n, StringComparison.OrdinalIgnoreCase)) { seen = true; break; }
                }
                if (!seen) names.Add(n);
            }
            if (names.Count == 0) return "";
            names.Sort(StringComparer.OrdinalIgnoreCase);
            StringBuilder sb = new StringBuilder();
            for (int i = 0; i < names.Count; i++)
            {
                sb.Append('|');
                sb.Append(names[i]);
            }
            sb.Append('|');
            return sb.ToString();
        }

        public static List<string> SplitSelectedPlayers(string raw)
        {
            List<string> names = new List<string>();
            if (string.IsNullOrEmpty(raw)) return names;
            string[] parts = raw.Split(new char[] { '|' }, StringSplitOptions.RemoveEmptyEntries);
            for (int i = 0; i < parts.Length; i++)
            {
                string n = parts[i].Trim();
                if (n.Length > 0) names.Add(n);
            }
            return names;
        }

        private static int ParseInt(string v, int fallback)
        {
            int n;
            if (int.TryParse(v.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out n)) return n;
            return fallback;
        }

        private static double ParseDouble(string v, double fallback)
        {
            double d;
            if (double.TryParse(v.Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out d)) return d;
            return fallback;
        }

        private static bool ParseBool(string v, bool fallback)
        {
            string t = v.Trim().ToLowerInvariant();
            if (t == "true" || t == "1" || t == "yes" || t == "on" || t == "oui") return true;
            if (t == "false" || t == "0" || t == "no" || t == "off" || t == "non") return false;
            return fallback;
        }

        private static int Clamp(int v, int lo, int hi)
        {
            if (v < lo) return lo;
            if (v > hi) return hi;
            return v;
        }

        private static double ClampDouble(double v, double lo, double hi)
        {
            if (double.IsNaN(v)) return lo;
            if (v < lo) return lo;
            if (v > hi) return hi;
            return v;
        }
    }

    internal sealed class KeyDef
    {
        public readonly string Key;
        public readonly string Label;
        public readonly int Vk;

        public KeyDef(string key, string label, int vk)
        {
            Key = key;
            Label = label;
            Vk = vk;
        }
    }

    // Shared key-name registry used by config.ini, the aimbot engine, the fly controller and the UI.
    // Config tokens are canonical (ESC, SPACE, F1, Z, ...); labels are what the French UI displays.
    internal static class KeyNames
    {
        private static readonly Dictionary<string, KeyDef> ByAlias = Build();

        private static Dictionary<string, KeyDef> Build()
        {
            Dictionary<string, KeyDef> d = new Dictionary<string, KeyDef>(StringComparer.OrdinalIgnoreCase);
            Add(d, "ESC", "Échap", 0x1B, "ESCAPE", "ECHAP");
            Add(d, "SPACE", "Espace", 0x20, "SPACEBAR", "ESPACE");
            Add(d, "TAB", "Tab", 0x09);
            Add(d, "ENTER", "Entrée", 0x0D, "RETURN");
            Add(d, "BACKSPACE", "Retour arrière", 0x08, "BACK");
            Add(d, "INSERT", "Inser", 0x2D, "INS");
            Add(d, "DELETE", "Suppr", 0x2E, "DEL");
            Add(d, "HOME", "Origine", 0x24);
            Add(d, "END", "Fin", 0x23);
            Add(d, "PAGEUP", "Page préc.", 0x21, "PGUP");
            Add(d, "PAGEDOWN", "Page suiv.", 0x22, "PGDN");
            Add(d, "UP", "Flèche haut", 0x26);
            Add(d, "DOWN", "Flèche bas", 0x28);
            Add(d, "LEFT", "Flèche gauche", 0x25);
            Add(d, "RIGHT", "Flèche droite", 0x27);
            Add(d, "CAPS", "Caps Lock", 0x14, "CAPSLOCK");
            Add(d, "SHIFT", "Shift", 0x10);
            Add(d, "LSHIFT", "Shift gauche", 0xA0, "LEFTSHIFT");
            Add(d, "RSHIFT", "Shift droit", 0xA1, "RIGHTSHIFT");
            Add(d, "CTRL", "Ctrl", 0x11, "CONTROL");
            Add(d, "LCTRL", "Ctrl gauche", 0xA2, "LEFTCONTROL");
            Add(d, "RCTRL", "Ctrl droit", 0xA3, "RIGHTCONTROL");
            Add(d, "ALT", "Alt", 0x12, "MENU");
            Add(d, "LALT", "Alt gauche", 0xA4, "LEFTALT");
            Add(d, "RALT", "Alt droit", 0xA5, "RIGHTALT");
            Add(d, "LMB", "LMB", 0x01, "LBUTTON", "MOUSELEFT");
            Add(d, "RMB", "RMB", 0x02, "RBUTTON", "MOUSERIGHT");
            Add(d, "MMB", "MMB", 0x04, "MBUTTON", "MOUSEMIDDLE");
            Add(d, "XBUTTON1", "XBUTTON1", 0x05, "X1", "MOUSEX1");
            Add(d, "XBUTTON2", "XBUTTON2", 0x06, "X2", "MOUSEX2");
            for (int i = 1; i <= 12; i++) Add(d, "F" + i.ToString(CultureInfo.InvariantCulture), "F" + i.ToString(CultureInfo.InvariantCulture), 0x70 + i - 1);
            for (int i = 0; i < 26; i++)
            {
                string k = ((char)('A' + i)).ToString();
                Add(d, k, k, 0x41 + i);
            }
            for (int i = 0; i <= 9; i++)
            {
                string k = i.ToString(CultureInfo.InvariantCulture);
                Add(d, k, k, 0x30 + i);
                Add(d, "NUMPAD" + k, "Num " + k, 0x60 + i);
            }
            Add(d, "NUMPADMULTIPLY", "Num *", 0x6A, "MULTIPLY");
            Add(d, "NUMPADADD", "Num +", 0x6B, "ADD");
            Add(d, "NUMPADSUBTRACT", "Num -", 0x6D, "SUBTRACT");
            Add(d, "NUMPADDECIMAL", "Num .", 0x6E, "DECIMAL");
            Add(d, "NUMPADDIVIDE", "Num /", 0x6F, "DIVIDE");
            return d;
        }

        private static void Add(Dictionary<string, KeyDef> d, string key, string label, int vk, params string[] aliases)
        {
            KeyDef def = new KeyDef(key, label, vk);
            d[key] = def;
            if (aliases == null) return;
            for (int i = 0; i < aliases.Length; i++) d[aliases[i]] = def;
        }

        public static bool TryResolve(string raw, out KeyDef def)
        {
            def = null;
            if (string.IsNullOrEmpty(raw)) return false;
            string t = raw.Trim();
            if (t.Length == 0) return false;
            if (ByAlias.TryGetValue(t, out def)) return true;
            if (t.StartsWith("VK_", StringComparison.OrdinalIgnoreCase) && t.Length > 3)
            {
                int code;
                if (int.TryParse(t.Substring(3), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out code) && code > 0 && code < 0xFF)
                {
                    string hex = code.ToString("X2", CultureInfo.InvariantCulture);
                    def = new KeyDef("VK_" + hex, "Touche " + hex, code);
                    return true;
                }
            }
            return false;
        }

        public static string Normalize(string raw, string fallback)
        {
            KeyDef d;
            if (TryResolve(raw, out d)) return d.Key;
            if (TryResolve(fallback, out d)) return d.Key;
            return "F1";
        }

        public static int ResolveVk(string raw, string fallback)
        {
            KeyDef d;
            if (TryResolve(raw, out d)) return d.Vk;
            if (TryResolve(fallback, out d)) return d.Vk;
            return 0;
        }

        public static string LabelOf(string raw, string fallback)
        {
            KeyDef d;
            if (TryResolve(raw, out d)) return d.Label;
            if (TryResolve(fallback, out d)) return d.Label;
            return fallback ?? "";
        }
    }

    internal static class NativeMethods
    {
        public const uint MOUSEEVENTF_MOVE = 0x0001;
        public const uint MOUSEEVENTF_LEFTDOWN = 0x0002;
        public const uint MOUSEEVENTF_LEFTUP = 0x0004;
        public const uint MONITOR_DEFAULTTONEAREST = 2;

        [DllImport("dwmapi.dll")]
        private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int value, int size);

        [DllImport("user32.dll")]
        private static extern bool ShowWindow(IntPtr hwnd, int cmd);
        [DllImport("user32.dll")]
        private static extern bool SetForegroundWindow(IntPtr hwnd);
        [DllImport("user32.dll")]
        private static extern bool BringWindowToTop(IntPtr hwnd);
        [DllImport("user32.dll")]
        private static extern bool SetWindowPos(IntPtr hwnd, IntPtr after, int x, int y, int cx, int cy, uint flags);

        // Explorer launches winexe children behind the active window; restore and pull the form forward.
        public static void ForceForeground(IntPtr hwnd)
        {
            if (hwnd == IntPtr.Zero) return;
            try
            {
                ShowWindow(hwnd, 9); // SW_RESTORE
                SetWindowPos(hwnd, new IntPtr(-1), 0, 0, 0, 0, 0x0001 | 0x0002 | 0x0040); // TOPMOST, no move/size
                SetWindowPos(hwnd, new IntPtr(-2), 0, 0, 0, 0, 0x0001 | 0x0002 | 0x0040); // NOTOPMOST
                BringWindowToTop(hwnd);
                SetForegroundWindow(hwnd);
            }
            catch (Exception) { }
        }

        // Blends the native caption into the plum theme on Windows 11; ignored on older builds.
        public static void ApplyPinkTitleBar(IntPtr hwnd)
        {
            if (hwnd == IntPtr.Zero) return;
            try
            {
                int dark = 1;
                DwmSetWindowAttribute(hwnd, 20, ref dark, sizeof(int));
                int caption = 25 | (19 << 8) | (25 << 16);
                DwmSetWindowAttribute(hwnd, 35, ref caption, sizeof(int));
                int text = 245 | (236 << 8) | (243 << 16);
                DwmSetWindowAttribute(hwnd, 36, ref text, sizeof(int));
            }
            catch (DllNotFoundException) { }
            catch (EntryPointNotFoundException) { }
            catch (Exception) { }
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct POINT
        {
            public int X;
            public int Y;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct RECT
        {
            public int Left;
            public int Top;
            public int Right;
            public int Bottom;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct MONITORINFO
        {
            public int cbSize;
            public RECT rcMonitor;
            public RECT rcWork;
            public uint dwFlags;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct MOUSEINPUT
        {
            public int dx;
            public int dy;
            public uint mouseData;
            public uint dwFlags;
            public uint time;
            public IntPtr dwExtraInfo;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct INPUT
        {
            public uint type;
            public MOUSEINPUT mi;
        }

        [DllImport("user32.dll")]
        public static extern short GetAsyncKeyState(int vKey);

        [DllImport("user32.dll")]
        public static extern IntPtr GetForegroundWindow();

        [DllImport("user32.dll")]
        public static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint lpdwProcessId);

        [DllImport("user32.dll")]
        public static extern bool GetClientRect(IntPtr hWnd, out RECT lpRect);

        [DllImport("user32.dll")]
        public static extern bool ClientToScreen(IntPtr hWnd, ref POINT lpPoint);

        [DllImport("user32.dll")]
        public static extern IntPtr MonitorFromWindow(IntPtr hwnd, uint dwFlags);

        [DllImport("user32.dll", CharSet = CharSet.Auto)]
        public static extern bool GetMonitorInfo(IntPtr hMonitor, ref MONITORINFO lpmi);

        [DllImport("user32.dll")]
        public static extern uint SendInput(uint nInputs, INPUT[] pInputs, int cbSize);

        [DllImport("user32.dll")]
        public static extern bool SetProcessDPIAware();

        [DllImport("user32.dll")]
        public static extern bool SetProcessDpiAwarenessContext(IntPtr value);

        // 1 ms system timer resolution so Thread.Sleep(1..2) in the aimbot loop stays tight.
        [DllImport("winmm.dll")]
        public static extern uint timeBeginPeriod(uint uPeriod);

        [DllImport("winmm.dll")]
        public static extern uint timeEndPeriod(uint uPeriod);
    }

    // Hides every top-level window of this process from screen capture (OBS, Game Bar,
    // Discord, etc.) while keeping it visible on the local monitor.
    // WDA_EXCLUDEFROMCAPTURE (Win10 2004+); WDA_MONITOR is the older black-box fallback.
    internal static class Streamproof
    {
        private const uint WDA_NONE = 0x00000000;
        private const uint WDA_MONITOR = 0x00000001;
        private const uint WDA_EXCLUDEFROMCAPTURE = 0x00000011;

        private delegate bool EnumWindowsProc(IntPtr hWnd, IntPtr lParam);

        [DllImport("user32.dll")]
        private static extern bool SetWindowDisplayAffinity(IntPtr hWnd, uint dwAffinity);

        [DllImport("user32.dll")]
        private static extern bool GetWindowDisplayAffinity(IntPtr hWnd, out uint pdwAffinity);

        [DllImport("user32.dll")]
        private static extern bool EnumWindows(EnumWindowsProc lpEnumFunc, IntPtr lParam);

        [DllImport("user32.dll")]
        private static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint lpdwProcessId);

        [DllImport("kernel32.dll")]
        private static extern uint GetCurrentProcessId();

        public static bool Enabled { get; private set; }

        public static bool Apply(IntPtr hwnd, bool on)
        {
            if (hwnd == IntPtr.Zero) return false;
            if (!on) return SetWindowDisplayAffinity(hwnd, WDA_NONE);
            if (SetWindowDisplayAffinity(hwnd, WDA_EXCLUDEFROMCAPTURE)) return true;
            return SetWindowDisplayAffinity(hwnd, WDA_MONITOR);
        }

        public static void ApplyIfEnabled(IntPtr hwnd)
        {
            if (Enabled && hwnd != IntPtr.Zero) Apply(hwnd, true);
        }

        public static bool SetEnabled(bool on)
        {
            Enabled = on;
            uint me = GetCurrentProcessId();
            bool all = true;
            EnumWindows(delegate(IntPtr h, IntPtr l)
            {
                uint pid;
                GetWindowThreadProcessId(h, out pid);
                if (pid == me && !Apply(h, on)) all = false;
                return true;
            }, IntPtr.Zero);
            return all;
        }

        public static uint AffinityOf(IntPtr hwnd)
        {
            uint a;
            if (hwnd == IntPtr.Zero || !GetWindowDisplayAffinity(hwnd, out a)) return 0;
            return a;
        }
    }
}
