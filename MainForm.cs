using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.IO;
using System.Threading;
using System.Windows.Forms;

namespace RobloxExternalAimbot
{
    internal sealed partial class MainForm : Form
    {
        private static readonly Color CBg = Color.FromArgb(255, 239, 246);
        private static readonly Color CCard = Color.FromArgb(255, 250, 252);
        private static readonly Color CInput = Color.FromArgb(255, 255, 255);
        private static readonly Color CText = Color.FromArgb(86, 48, 70);
        private static readonly Color CMuted = Color.FromArgb(184, 124, 152);
        private static readonly Color CAccent = Color.FromArgb(255, 92, 158);
        private static readonly Color CAccentSoft = Color.FromArgb(255, 149, 194);
        private static readonly Color CAccentInk = Color.FromArgb(255, 255, 255);
        private static readonly Color CAccentHover = Color.FromArgb(255, 122, 180);
        private static readonly Color CGreen = Color.FromArgb(34, 150, 110);
        private static readonly Color CGhost = Color.FromArgb(255, 228, 239);
        private static readonly Color CGhostHover = Color.FromArgb(255, 208, 227);

        private readonly AimbotEngine engine;
        private readonly string baseConfigPath;
        private readonly string configDir;
        private readonly string profilesDir;
        private readonly List<string> configProfiles = new List<string>();
        private bool configListLoading;
        private readonly System.Windows.Forms.Timer statsTimer = new System.Windows.Forms.Timer();
        private readonly System.Windows.Forms.Timer saveTimer = new System.Windows.Forms.Timer();
        private readonly System.Windows.Forms.Timer fadeTimer = new System.Windows.Forms.Timer();
        private const int FadeMs = 200;
        private int fadeStartTick;
        private HudForm hud;
        private bool loading;
        private bool dirty;

        public MainForm(AimbotEngine engine)
        {
            this.engine = engine;
            baseConfigPath = Path.GetFullPath(engine.ConfigPath);
            configDir = Path.GetDirectoryName(baseConfigPath);
            profilesDir = Path.Combine(configDir, "config");
            // Create the profile folder up front so users see it next to the exe.
            try { Directory.CreateDirectory(profilesDir); }
            catch (Exception) { }
            BuildUi();
            RefreshConfigProfiles(baseConfigPath);
            hud = new HudForm(engine);
            LoadConfigToUi();
            engine.ApplySettings(BuildSettings());
            engine.ActiveChanged += Engine_ActiveChanged;

            statsTimer.Interval = 60;
            statsTimer.Tick += StatsTimer_Tick;
            statsTimer.Start();

            saveTimer.Interval = 1300;
            saveTimer.Tick += SaveTimer_Tick;

            fadeTimer.Interval = 15;
            fadeTimer.Tick += FadeTimer_Tick;

            UpdateActiveUi();
            UpdateStatsUi();
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            if (IsDisposed) return;
            // Always open focused in front, even when launched from a shell or shortcut.
            NativeMethods.ForceForeground(Handle);
            WindowState = FormWindowState.Normal;
            Activate();
            BringToFront();
            fadeStartTick = Environment.TickCount;
            Opacity = 0.0;
            fadeTimer.Start();
        }

        private void FadeTimer_Tick(object sender, EventArgs e)
        {
            if (IsDisposed || !Visible)
            {
                fadeTimer.Stop();
                return;
            }
            int elapsed = unchecked(Environment.TickCount - fadeStartTick);
            double t = elapsed / (double)FadeMs;
            if (t >= 1.0)
            {
                Opacity = 1.0;
                fadeTimer.Stop();
                return;
            }
            Opacity = Ui.EaseOut(t);
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            statsTimer.Stop();
            saveTimer.Stop();
            fadeTimer.Stop();
            if (tabAnimTimer != null) tabAnimTimer.Stop();
            if (hud != null)
            {
                hud.EnabledHud = false;
                hud.Dispose();
                hud = null;
            }
            engine.ActiveChanged -= Engine_ActiveChanged;
            engine.Stop();
            base.OnFormClosing(e);
        }

        private void HudToggle_Changed(object sender, EventArgs e)
        {
            if (loading) return;
            if (hud != null) hud.EnabledHud = chkHud.Checked;
            OnSettingChanged();
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            NativeMethods.ApplyPinkTitleBar(Handle);
            Streamproof.ApplyIfEnabled(Handle);
        }

        private void ToggleStreamproof()
        {
            SetStreamproof(!streamproof, true);
        }

        private void SetStreamproof(bool on, bool persist)
        {
            streamproof = on;
            Streamproof.SetEnabled(on);
            UpdateStreamproofUi();
            if (persist) OnSettingChanged();
        }

        private void LoadConfigToUi()
        {
            loading = true;
            Settings s = Settings.Load(engine.ConfigPath);

            rowFov.Value = s.FovRadius;
            rowSmooth.Value = s.Smoothing;
            rowStep.Value = s.MaxStep;
            rowDelay.Value = s.LoopDelayMs;
            comboAimPoint.SelectedIndex = s.AimAtHead ? 1 : 0;
            string langCode = Settings.NormalizeLanguage(s.Language);
            languageLoading = true;
            int langIdx = 0;
            for (int i = 0; i < LanguageCodes.Length; i++)
            {
                if (LanguageCodes[i] == langCode) { langIdx = i; break; }
            }
            comboLanguage.SelectedIndex = langIdx;
            languageLoading = false;
            Lang.SetLanguage(langCode);
            chkEspAim.Checked = s.EspAimEnabled;
            chkSilentAim.Checked = s.SilentAim;
            chkFovCircle.Checked = s.ShowFovCircle;
            chkWallCheck.Checked = s.WallCheck;
            chkRoblox.Checked = s.AimOnlyInRoblox;
            chkHud.Checked = s.ShowHud;

            chkEspEnabled.Checked = s.EspEnabled;
            chkEspBox.Checked = s.EspShowBox;
            chkEspName.Checked = s.EspShowName;
            chkEspDistance.Checked = s.EspShowDistance;
            chkEspHealth.Checked = s.EspShowHealth;
            chkEspLines.Checked = s.EspShowLines;
            chkEspSelf.Checked = s.EspShowSelf;
            chkTrigger.Checked = s.TriggerEnabled;
            rowTriFov.Value = s.TriggerFov;
            rowTriDelay.Value = s.TriggerDelayMs;
            rowTriHold.Value = s.TriggerHoldMs;
            rowTriCooldown.Value = s.TriggerCooldownMs;
            comboTriggerPoint.SelectedIndex = s.TriggerAtHead ? 1 : 0;
            triggerKey = Settings.NormalizeTriggerKey(s.TriggerKey);
            int triSel = 0;
            for (int i = 0; i < triggerKeys.Count; i++)
            {
                if (string.Equals(triggerKeys[i].Key, triggerKey, StringComparison.OrdinalIgnoreCase))
                {
                    triSel = i;
                    break;
                }
            }
            comboTriggerKey.SelectedIndex = triSel;
            lblTriggerStatus.Text = s.TriggerEnabled ? "Trigger prêt" : "Trigger désactivé";

            chkRage.Checked = s.RageEnabled;
            rowRageFov.Value = s.RageFov;
            rowRagePredict.Value = s.RagePredictionMs;
            chkRageTeleport.Checked = s.RageTeleport;
            rowRageTeleportDist.Value = s.RageTeleportDistance;
            chkRageAutoFire.Checked = s.RageAutoFire;
            rowRageFireInterval.Value = s.RageFireIntervalMs;
            comboRagePoint.SelectedIndex = s.RageAtHead ? 1 : 0;
            string ragePrio = Settings.NormalizeRagePriority(s.RagePriority);
            comboRagePriority.SelectedIndex = ragePrio == "DISTANCE" ? 1 : (ragePrio == "HEALTH" ? 2 : 0);
            rageKey = Settings.NormalizeTriggerKey(s.RageKey);
            int rageSel = 0;
            for (int i = 0; i < rageKeys.Count; i++)
            {
                if (string.Equals(rageKeys[i].Key, rageKey, StringComparison.OrdinalIgnoreCase))
                {
                    rageSel = i;
                    break;
                }
            }
            comboRageKey.SelectedIndex = rageSel;

            rowSilentFov.Value = s.SilentFov;
            comboSilentPoint.SelectedIndex = s.SilentAtHead ? 1 : 0;
            string silentPrio = Settings.NormalizeRagePriority(s.SilentPriority);
            comboSilentPriority.SelectedIndex = silentPrio == "DISTANCE" ? 1 : (silentPrio == "HEALTH" ? 2 : 0);
            chkSilentWallCheck.Checked = s.SilentWallCheck;
            chkSilentShowFov.Checked = s.SilentShowFov;
            silentKey = Settings.NormalizeTriggerKey(s.SilentKey);
            int silentSel = 0;
            for (int i = 0; i < silentKeys.Count; i++)
            {
                if (string.Equals(silentKeys[i].Key, silentKey, StringComparison.OrdinalIgnoreCase))
                {
                    silentSel = i;
                    break;
                }
            }
            comboSilentKey.SelectedIndex = silentSel;
            chkSilentAutoFire.Checked = s.SilentAutoFire;
            rowSilentHold.Value = s.SilentHoldMs;
            rowSilentCooldown.Value = s.SilentCooldownMs;
            chkCurveEnabled.Checked = s.CurveEnabled;
            rowCurveBend.Value = s.CurveBend;
            rowCurveSpeed.Value = s.CurveSpeedMs;
            curveStyle = Settings.NormalizeCurveStyle(s.CurveStyle);
            comboCurveStyle.SelectedIndex = curveStyle == BulletCurve.StyleWave ? 1 : (curveStyle == BulletCurve.StyleSpiral ? 2 : 0);
            lblSilentStatus.Text = s.SilentAim ? "Silent aim prêt" : "Silent aim désactivé";
            lblRageStatus.Text = s.RageEnabled ? "Ragebot prêt" : "Ragebot désactivé";

            rowEspDist.Value = s.EspMaxDistance;
            rowEspHeight.Value = s.EspBoxHeight;
            selectedPlayers = Settings.NormalizeSelectedPlayers(s.EspSelectedPlayers);
            chkEspOnlySelected.Checked = s.EspOnlySelected;
            UpdateEspSelectButton();
            lblEspStatus.Text = "ESP en attente de Roblox…";

            chkFly.Checked = s.FlyEnabled;
            rowFlySpeed.Value = s.FlySpeed;
            lblFlyStatus.Text = "Fly en attente de Roblox…";

            pauseKey = KeyNames.Normalize(s.PauseKey, "F1");
            flyToggleKey = KeyNames.Normalize(s.FlyToggleKey, "F2");
            flyStopKey = KeyNames.Normalize(s.FlyStopKey, "ESC");
            flyForwardKey = KeyNames.Normalize(s.FlyForwardKey, "Z");
            flyBackKey = KeyNames.Normalize(s.FlyBackKey, "S");
            flyLeftKey = KeyNames.Normalize(s.FlyLeftKey, "Q");
            flyRightKey = KeyNames.Normalize(s.FlyRightKey, "D");
            flyUpKey = KeyNames.Normalize(s.FlyUpKey, "SPACE");
            flyDownKey = KeyNames.Normalize(s.FlyDownKey, "CTRL");
            teleportKey = KeyNames.Normalize(s.TeleportKey, "F3");

            int sel = 0;
            for (int i = 0; i < activations.Count; i++)
            {
                if (string.Equals(activations[i].Key, s.Activation, StringComparison.OrdinalIgnoreCase))
                {
                    sel = i;
                    break;
                }
            }
            comboActivation.SelectedIndex = sel;

            streamproof = s.Streamproof;
            Streamproof.SetEnabled(streamproof);
            UpdateStreamproofUi();

            loading = false;
            UpdateKeyBindUi();
            Lang.Apply(this);
            if (hud != null) hud.EnabledHud = s.ShowHud;
        }

        private Settings BuildSettings()
        {
            Settings s = new Settings();
            s.FovRadius = (int)Math.Round(rowFov.Value);
            s.Smoothing = rowSmooth.Value;
            s.MaxStep = (int)Math.Round(rowStep.Value);
            s.LoopDelayMs = (int)Math.Round(rowDelay.Value);
            s.EspAimEnabled = chkEspAim.Checked;
            s.SilentAim = chkSilentAim.Checked;
            s.ShowFovCircle = chkFovCircle.Checked;
            s.WallCheck = chkWallCheck.Checked;
            s.AimAtHead = comboAimPoint.SelectedIndex == 1;
            s.AimOnlyInRoblox = chkRoblox.Checked;
            s.ShowHud = chkHud.Checked;
            s.EspEnabled = chkEspEnabled.Checked;
            s.EspShowBox = chkEspBox.Checked;
            s.EspShowName = chkEspName.Checked;
            s.EspShowDistance = chkEspDistance.Checked;
            s.EspShowHealth = chkEspHealth.Checked;
            s.EspShowLines = chkEspLines.Checked;
            s.EspShowSelf = chkEspSelf.Checked;
            s.TriggerEnabled = chkTrigger.Checked;
            s.TriggerFov = (int)Math.Round(rowTriFov.Value);
            s.TriggerDelayMs = (int)Math.Round(rowTriDelay.Value);
            s.TriggerHoldMs = (int)Math.Round(rowTriHold.Value);
            s.TriggerCooldownMs = (int)Math.Round(rowTriCooldown.Value);
            s.TriggerAtHead = comboTriggerPoint.SelectedIndex == 1;
            int triSel = comboTriggerKey.SelectedIndex;
            s.TriggerKey = (triSel >= 0 && triSel < triggerKeys.Count) ? triggerKeys[triSel].Key : "ALWAYS";
            s.RageEnabled = chkRage.Checked;
            s.RageFov = (int)Math.Round(rowRageFov.Value);
            s.RagePredictionMs = (int)Math.Round(rowRagePredict.Value);
            s.RageTeleport = chkRageTeleport.Checked;
            s.RageTeleportDistance = rowRageTeleportDist.Value;
            s.RageAutoFire = chkRageAutoFire.Checked;
            s.RageFireIntervalMs = (int)Math.Round(rowRageFireInterval.Value);
            s.RageAtHead = comboRagePoint.SelectedIndex == 1;
            int ragePrioSel = comboRagePriority.SelectedIndex;
            s.RagePriority = ragePrioSel == 1 ? "DISTANCE" : (ragePrioSel == 2 ? "HEALTH" : "CROSSHAIR");
            int rageSel = comboRageKey.SelectedIndex;
            s.RageKey = (rageSel >= 0 && rageSel < rageKeys.Count) ? rageKeys[rageSel].Key : "ALWAYS";
            s.SilentFov = (int)Math.Round(rowSilentFov.Value);
            s.SilentAtHead = comboSilentPoint.SelectedIndex == 1;
            int silentPrioSel = comboSilentPriority.SelectedIndex;
            s.SilentPriority = silentPrioSel == 1 ? "DISTANCE" : (silentPrioSel == 2 ? "HEALTH" : "CROSSHAIR");
            int silentSel = comboSilentKey.SelectedIndex;
            s.SilentKey = (silentSel >= 0 && silentSel < silentKeys.Count) ? silentKeys[silentSel].Key : "ALWAYS";
            s.SilentWallCheck = chkSilentWallCheck.Checked;
            s.SilentShowFov = chkSilentShowFov.Checked;
            s.SilentAutoFire = chkSilentAutoFire.Checked;
            s.SilentHoldMs = (int)Math.Round(rowSilentHold.Value);
            s.SilentCooldownMs = (int)Math.Round(rowSilentCooldown.Value);
            s.CurveEnabled = chkCurveEnabled.Checked;
            s.CurveBend = (int)Math.Round(rowCurveBend.Value);
            s.CurveSpeedMs = (int)Math.Round(rowCurveSpeed.Value);
            int curveSel = comboCurveStyle.SelectedIndex;
            s.CurveStyle = curveSel == 1 ? BulletCurve.StyleWave : (curveSel == 2 ? BulletCurve.StyleSpiral : BulletCurve.StyleArc);
            s.EspMaxDistance = (int)Math.Round(rowEspDist.Value);
            s.EspBoxHeight = rowEspHeight.Value;
            s.EspOnlySelected = chkEspOnlySelected.Checked;
            s.EspSelectedPlayers = selectedPlayers;
            s.FlyEnabled = chkFly.Checked;
            s.FlySpeed = rowFlySpeed.Value;
            s.PauseKey = pauseKey;
            s.FlyToggleKey = flyToggleKey;
            s.FlyStopKey = flyStopKey;
            s.FlyForwardKey = flyForwardKey;
            s.FlyBackKey = flyBackKey;
            s.FlyLeftKey = flyLeftKey;
            s.FlyRightKey = flyRightKey;
            s.FlyUpKey = flyUpKey;
            s.FlyDownKey = flyDownKey;
            s.TeleportKey = teleportKey;
            s.Streamproof = streamproof;
            int langSel = comboLanguage.SelectedIndex;
            s.Language = (langSel >= 0 && langSel < LanguageCodes.Length) ? LanguageCodes[langSel] : "FR";

            int sel = comboActivation.SelectedIndex;
            s.Activation = (sel >= 0 && sel < activations.Count) ? activations[sel].Key : "RMB";
            return s;
        }

        private void OnSettingChanged()
        {
            if (loading) return;
            engine.ApplySettings(BuildSettings());
            dirty = true;
            btnSave.Text = Lang.T("Enregistrer *");
        }

        private void ComboLanguage_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (loading || languageLoading) return;
            int idx = comboLanguage.SelectedIndex;
            if (idx < 0 || idx >= LanguageCodes.Length) return;
            Lang.SetLanguage(LanguageCodes[idx]);
            Lang.Apply(this);
            UpdateKeyBindUi();
            UpdateActiveUi();
            UpdateStatsUi();
            UpdateEspSelectButton();
            OnSettingChanged();
        }

        private void UpdateEspSelectButton()
        {
            int count = Settings.SplitSelectedPlayers(selectedPlayers).Count;
            if (chkEspOnlySelected != null && chkEspOnlySelected.Checked)
                btnEspSelect.Text = Lang.F("Sélection : {0}", count.ToString());
            else
                btnEspSelect.Text = Lang.T("Choisir joueurs…");
        }

        private void BtnEspSelect_Click(object sender, EventArgs e)
        {
            Settings current = BuildSettings();
            using (EspSelectForm dlg = new EspSelectForm(engine, current))
            {
                if (dlg.ShowDialog(this) != DialogResult.OK) return;
                selectedPlayers = dlg.SelectedPlayers;
                loading = true;
                chkEspOnlySelected.Checked = dlg.OnlySelected;
                loading = false;
                UpdateEspSelectButton();
                Settings saved = BuildSettings();
                engine.ApplySettings(saved);
                Settings.Save(engine.ConfigPath, saved);
                dirty = false;
                btnSave.Text = Lang.T("Enregistré");
                saveTimer.Stop();
                saveTimer.Start();
            }
        }

        private void BtnSave_Click(object sender, EventArgs e)
        {
            Settings.Save(engine.ConfigPath, BuildSettings());
            dirty = false;
            btnSave.Text = Lang.T("Enregistré");
            saveTimer.Stop();
            saveTimer.Start();
        }

        private void BtnSaveAs_Click(object sender, EventArgs e)
        {
            string suggested = "ma_config.ini";
            if (!SamePath(engine.ConfigPath, baseConfigPath)) suggested = Path.GetFileName(engine.ConfigPath);
            string name = PromptConfigName(suggested);
            if (name == null) return;
            SaveConfigAs(name);
        }

        // Validates a user-typed profile name; returns null when empty or unsafe.
        private static string NormalizeConfigName(string raw)
        {
            if (raw == null) return null;
            string name = raw.Trim();
            if (name.Length == 0) return null;
            if (name == "." || name == "..") return null;
            char[] bad = Path.GetInvalidFileNameChars();
            for (int i = 0; i < name.Length; i++)
            {
                char c = name[i];
                if (c == '/' || c == '\\' || c == ':') return null;
                for (int k = 0; k < bad.Length; k++)
                {
                    if (c == bad[k]) return null;
                }
            }
            if (!name.EndsWith(".ini", StringComparison.OrdinalIgnoreCase)) name += ".ini";
            if (name.Length <= 4) return null;
            return name;
        }

        private string PromptConfigName(string suggested)
        {
            using (Form dlg = new Form())
            {
                dlg.Text = Lang.T("Enregistrer la configuration");
                dlg.FormBorderStyle = FormBorderStyle.FixedDialog;
                dlg.StartPosition = FormStartPosition.CenterParent;
                dlg.MaximizeBox = false;
                dlg.MinimizeBox = false;
                dlg.ShowInTaskbar = false;
                dlg.ClientSize = new Size(380, 174);
                dlg.BackColor = CBg;
                dlg.ForeColor = CText;
                dlg.Font = new Font("Segoe UI", 9f, FontStyle.Regular);

                Label lblName = new Label();
                lblName.Text = Lang.T("Nom de la configuration :");
                lblName.Bounds = new Rectangle(18, 16, 344, 20);
                lblName.ForeColor = CText;
                lblName.BackColor = Color.Transparent;
                dlg.Controls.Add(lblName);

                TextBox box = new TextBox();
                box.Text = suggested;
                box.Bounds = new Rectangle(18, 42, 344, 28);
                box.Font = new Font("Segoe UI", 10f, FontStyle.Regular);
                box.BackColor = CInput;
                box.ForeColor = CText;
                box.BorderStyle = BorderStyle.FixedSingle;
                dlg.Controls.Add(box);

                Label lblDir = new Label();
                lblDir.Text = Lang.T("Dossier de destination : config");
                lblDir.Bounds = new Rectangle(18, 76, 344, 18);
                lblDir.ForeColor = CMuted;
                lblDir.BackColor = Color.Transparent;
                lblDir.Font = new Font("Segoe UI", 8.25f, FontStyle.Regular);
                dlg.Controls.Add(lblDir);

                Label lblErr = new Label();
                lblErr.Text = "";
                lblErr.Bounds = new Rectangle(18, 98, 344, 16);
                lblErr.ForeColor = Color.FromArgb(214, 51, 108);
                lblErr.BackColor = Color.Transparent;
                lblErr.Font = new Font("Segoe UI", 8.25f, FontStyle.Regular);
                dlg.Controls.Add(lblErr);

                FlatButton ok = new FlatButton();
                ok.Text = Lang.T("Enregistrer");
                ok.Bounds = new Rectangle(160, 126, 100, 32);
                ok.SetColors(CAccent, CAccentInk, CAccentHover);
                dlg.Controls.Add(ok);

                FlatButton cancel = new FlatButton();
                cancel.Text = Lang.T("Annuler");
                cancel.Bounds = new Rectangle(266, 126, 96, 32);
                cancel.SetColors(CGhost, CText, CGhostHover);
                cancel.DialogResult = DialogResult.Cancel;
                dlg.Controls.Add(cancel);

                dlg.AcceptButton = ok;
                dlg.CancelButton = cancel;

                string chosen = null;
                ok.Click += delegate
                {
                    string name = NormalizeConfigName(box.Text);
                    if (name == null)
                    {
                        lblErr.Text = Lang.T("Nom de configuration invalide");
                        box.Focus();
                        box.SelectAll();
                        return;
                    }
                    chosen = name;
                    dlg.DialogResult = DialogResult.OK;
                    dlg.Close();
                };
                dlg.Shown += delegate
                {
                    NativeMethods.ApplyPinkTitleBar(dlg.Handle);
                    box.Focus();
                    box.SelectAll();
                };
                if (dlg.ShowDialog(this) != DialogResult.OK) return null;
                return chosen;
            }
        }

        // Saves the current UI settings under config\<name>.ini and makes it the active profile.
        private string SaveConfigAs(string rawName)
        {
            string name = NormalizeConfigName(rawName);
            if (name == null)
            {
                lblStatus.Text = Lang.T("Nom de configuration invalide");
                return null;
            }
            try
            {
                Directory.CreateDirectory(profilesDir);
                string dest = Path.GetFullPath(Path.Combine(profilesDir, name));
                Settings.Save(dest, BuildSettings());
                engine.SetConfigPath(dest);
                engine.ApplySettings(BuildSettings());
                dirty = false;
                btnSave.Text = Lang.T("Enregistré");
                saveTimer.Stop();
                saveTimer.Start();
                RefreshConfigProfiles(dest);
                lblStatus.Text = Lang.F("Config enregistrée : {0}", name);
                return dest;
            }
            catch (Exception ex)
            {
                lblStatus.Text = Lang.F("Enregistrement impossible : {0}", ex.Message);
                return null;
            }
        }

        private void BtnDelete_Click(object sender, EventArgs e)
        {
            string current = Path.GetFullPath(engine.ConfigPath);
            if (SamePath(current, baseConfigPath))
            {
                lblStatus.Text = Lang.T("Configuration de base non supprimable");
                return;
            }
            if (!ConfirmDeleteConfig(Path.GetFileName(current))) return;
            DeleteActiveConfig();
        }

        // Removes the active profile file and falls back to base config.ini.
        private bool DeleteActiveConfig()
        {
            string current = Path.GetFullPath(engine.ConfigPath);
            if (SamePath(current, baseConfigPath))
            {
                lblStatus.Text = Lang.T("Configuration de base non supprimable");
                return false;
            }
            string name = Path.GetFileName(current);
            try
            {
                if (File.Exists(current)) File.Delete(current);
                engine.SetConfigPath(baseConfigPath);
                LoadConfigToUi();
                engine.ApplySettings(BuildSettings());
                dirty = false;
                btnSave.Text = Lang.T("Enregistrer");
                saveTimer.Stop();
                RefreshConfigProfiles(baseConfigPath);
                lblStatus.Text = Lang.F("Config supprimée : {0}", name);
                return true;
            }
            catch (Exception ex)
            {
                lblStatus.Text = Lang.F("Suppression impossible : {0}", ex.Message);
                RefreshConfigProfiles(engine.ConfigPath);
                return false;
            }
        }

        private bool ConfirmDeleteConfig(string name)
        {
            using (Form dlg = new Form())
            {
                dlg.Text = Lang.T("Supprimer la configuration");
                dlg.FormBorderStyle = FormBorderStyle.FixedDialog;
                dlg.StartPosition = FormStartPosition.CenterParent;
                dlg.MaximizeBox = false;
                dlg.MinimizeBox = false;
                dlg.ShowInTaskbar = false;
                dlg.ClientSize = new Size(380, 146);
                dlg.BackColor = CBg;
                dlg.ForeColor = CText;
                dlg.Font = new Font("Segoe UI", 9f, FontStyle.Regular);

                Label lblMsg = new Label();
                lblMsg.Text = Lang.F("Supprimer la configuration « {0} » ?", name);
                lblMsg.Bounds = new Rectangle(18, 20, 344, 22);
                lblMsg.ForeColor = CText;
                lblMsg.BackColor = Color.Transparent;
                dlg.Controls.Add(lblMsg);

                Label lblWarn = new Label();
                lblWarn.Text = Lang.T("Cette action est définitive.");
                lblWarn.Bounds = new Rectangle(18, 46, 344, 18);
                lblWarn.ForeColor = CMuted;
                lblWarn.BackColor = Color.Transparent;
                lblWarn.Font = new Font("Segoe UI", 8.25f, FontStyle.Regular);
                dlg.Controls.Add(lblWarn);

                FlatButton ok = new FlatButton();
                ok.Text = Lang.T("Supprimer");
                ok.Bounds = new Rectangle(160, 96, 100, 32);
                ok.SetColors(CAccent, CAccentInk, CAccentHover);
                ok.DialogResult = DialogResult.OK;
                dlg.Controls.Add(ok);

                FlatButton cancel = new FlatButton();
                cancel.Text = Lang.T("Annuler");
                cancel.Bounds = new Rectangle(266, 96, 96, 32);
                cancel.SetColors(CGhost, CText, CGhostHover);
                cancel.DialogResult = DialogResult.Cancel;
                dlg.Controls.Add(cancel);

                dlg.AcceptButton = ok;
                dlg.CancelButton = cancel;
                dlg.Shown += delegate { NativeMethods.ApplyPinkTitleBar(dlg.Handle); };
                return dlg.ShowDialog(this) == DialogResult.OK;
            }
        }

        private void SaveTimer_Tick(object sender, EventArgs e)
        {
            saveTimer.Stop();
            if (!dirty) btnSave.Text = Lang.T("Enregistrer");
        }

        private void BtnReload_Click(object sender, EventArgs e)
        {
            LoadConfigToUi();
            engine.ApplySettings(BuildSettings());
            dirty = false;
            btnSave.Text = Lang.T("Enregistrer");
        }

        private static bool SamePath(string a, string b)
        {
            if (string.IsNullOrEmpty(a) || string.IsNullOrEmpty(b)) return false;
            return string.Equals(Path.GetFullPath(a), Path.GetFullPath(b), StringComparison.OrdinalIgnoreCase);
        }

        // Rebuilds the profile dropdown: config.ini of the app folder first, then every
        // config\*.ini profile sorted by name. Legacy configs\*.ini folders stay listed.
        private void RefreshConfigProfiles(string selectPath)
        {
            if (comboConfig == null) return;
            string active = string.IsNullOrEmpty(selectPath) ? Path.GetFullPath(engine.ConfigPath) : Path.GetFullPath(selectPath);
            configProfiles.Clear();
            List<string> labels = new List<string>();
            configProfiles.Add(baseConfigPath);
            labels.Add(Path.GetFileName(baseConfigPath));
            string[] scanDirs = new string[] { profilesDir, Path.Combine(configDir, "configs") };
            string[] scanPrefix = new string[] { "config/", "configs/" };
            for (int d = 0; d < scanDirs.Length; d++)
            {
                string dir = scanDirs[d];
                if (!Directory.Exists(dir)) continue;
                string[] files = Directory.GetFiles(dir, "*.ini");
                Array.Sort(files, StringComparer.OrdinalIgnoreCase);
                for (int i = 0; i < files.Length; i++)
                {
                    string full = Path.GetFullPath(files[i]);
                    if (SamePath(full, baseConfigPath)) continue;
                    bool dup = false;
                    for (int k = 0; k < configProfiles.Count; k++)
                    {
                        if (SamePath(configProfiles[k], full)) { dup = true; break; }
                    }
                    if (dup) continue;
                    string label = Path.GetFileName(full);
                    for (int k = 0; k < labels.Count; k++)
                    {
                        if (string.Equals(labels[k], label, StringComparison.OrdinalIgnoreCase)) { label = scanPrefix[d] + label; break; }
                    }
                    configProfiles.Add(full);
                    labels.Add(label);
                }
            }
            bool hasActive = false;
            for (int i = 0; i < configProfiles.Count; i++)
            {
                if (SamePath(configProfiles[i], active)) { hasActive = true; break; }
            }
            if (!hasActive)
            {
                configProfiles.Add(active);
                labels.Add(Path.GetFileName(active));
            }
            configListLoading = true;
            comboConfig.ClearItems();
            int sel = 0;
            for (int i = 0; i < configProfiles.Count; i++)
            {
                comboConfig.AddItem(labels[i]);
                if (SamePath(configProfiles[i], active)) sel = i;
            }
            comboConfig.SelectedIndex = sel;
            configListLoading = false;
        }

        private void ComboConfig_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (configListLoading || loading) return;
            int idx = comboConfig.SelectedIndex;
            if (idx < 0 || idx >= configProfiles.Count) return;
            string path = configProfiles[idx];
            if (SamePath(path, engine.ConfigPath)) return;
            SwitchConfig(path);
        }

        private void SwitchConfig(string path)
        {
            if (string.IsNullOrEmpty(path) || !File.Exists(path))
            {
                lblStatus.Text = Lang.F("Config introuvable : {0}", path == null ? "" : Path.GetFileName(path));
                RefreshConfigProfiles(engine.ConfigPath);
                return;
            }
            try
            {
                // Keep unsaved edits in the profile being left before loading the next one.
                if (dirty) { Settings.Save(engine.ConfigPath, BuildSettings()); dirty = false; }
                engine.SetConfigPath(path);
                LoadConfigToUi();
                engine.ApplySettings(BuildSettings());
                dirty = false;
                btnSave.Text = Lang.T("Enregistrer");
                saveTimer.Stop();
                RefreshConfigProfiles(path);
                lblStatus.Text = Lang.F("Config active : {0}", Path.GetFileName(path));
            }
            catch (Exception ex)
            {
                lblStatus.Text = Lang.F("Changement impossible : {0}", ex.Message);
                RefreshConfigProfiles(engine.ConfigPath);
            }
        }

        private void BtnImport_Click(object sender, EventArgs e)
        {
            using (OpenFileDialog dlg = new OpenFileDialog())
            {
                dlg.Title = Lang.T("Importer une configuration Ayzen");
                dlg.Filter = "Configuration Ayzen (*.ini)|*.ini|Tous les fichiers (*.*)|*.*";
                dlg.CheckFileExists = true;
                string legacyDir = Path.Combine(configDir, "configs");
                dlg.InitialDirectory = Directory.Exists(profilesDir) ? profilesDir : (Directory.Exists(legacyDir) ? legacyDir : configDir);
                if (dlg.ShowDialog(this) != DialogResult.OK) return;
                try
                {
                    string src = Path.GetFullPath(dlg.FileName);
                    Settings.Load(src);
                    string name = Path.GetFileName(src);
                    if (!name.EndsWith(".ini", StringComparison.OrdinalIgnoreCase)) name += ".ini";
                    Directory.CreateDirectory(profilesDir);
                    string dest = Path.GetFullPath(Path.Combine(profilesDir, name));
                    if (!SamePath(src, dest)) File.Copy(src, dest, true);
                    RefreshConfigProfiles(dest);
                    SwitchConfig(dest);
                    lblStatus.Text = Lang.F("Config importée : {0}", name);
                }
                catch (Exception ex)
                {
                    lblStatus.Text = Lang.F("Import impossible : {0}", ex.Message);
                }
            }
        }

        private void BtnExport_Click(object sender, EventArgs e)
        {
            using (SaveFileDialog dlg = new SaveFileDialog())
            {
                dlg.Title = Lang.T("Exporter la configuration Ayzen");
                dlg.Filter = "Configuration Ayzen (*.ini)|*.ini";
                dlg.FileName = Path.GetFileName(engine.ConfigPath);
                dlg.InitialDirectory = configDir;
                dlg.OverwritePrompt = true;
                if (dlg.ShowDialog(this) != DialogResult.OK) return;
                try
                {
                    string dest = dlg.FileName;
                    if (!dest.EndsWith(".ini", StringComparison.OrdinalIgnoreCase)) dest += ".ini";
                    Settings.Save(dest, BuildSettings());
                    RefreshConfigProfiles(engine.ConfigPath);
                    lblStatus.Text = Lang.F("Config exportée : {0}", Path.GetFileName(dest));
                }
                catch (Exception ex)
                {
                    lblStatus.Text = Lang.F("Export impossible : {0}", ex.Message);
                }
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            Rectangle r = new Rectangle(0, 0, Math.Max(1, ClientSize.Width), Math.Max(1, ClientSize.Height));
            using (LinearGradientBrush bg = new LinearGradientBrush(r,
                Color.FromArgb(255, 240, 247), Color.FromArgb(255, 220, 236), LinearGradientMode.ForwardDiagonal))
            {
                g.FillRectangle(bg, r);
            }
            // Soft white glow behind the header.
            using (GraphicsPath gp = new GraphicsPath())
            {
                gp.AddEllipse(-80, -110, 520, 260);
                using (PathGradientBrush pb = new PathGradientBrush(gp))
                {
                    pb.CenterColor = Color.FromArgb(150, 255, 255, 255);
                    pb.SurroundColors = new Color[] { Color.FromArgb(0, 255, 255, 255) };
                    g.FillPath(pb, gp);
                }
            }
            // Kitty face next to the title.
            Ui.DrawKitty(g, 352f, 32f, 46f, 235);
            // Decorative bows and sparkles around the header edges.
            Ui.DrawBow(g, 1118f, 26f, 12f, Color.FromArgb(180, 255, 92, 158));
            Ui.DrawSparkle(g, 412f, 16f, 7f, Color.FromArgb(210, 255, 92, 158));
            Ui.DrawSparkle(g, 426f, 44f, 4f, Color.FromArgb(180, 255, 149, 194));
            Ui.DrawSparkle(g, 1092f, 50f, 5f, Color.FromArgb(190, 255, 149, 194));
            Ui.DrawSparkle(g, 18f, 66f, 4.5f, Color.FromArgb(170, 255, 92, 158));
            Ui.DrawSparkle(g, 1140f, 700f, 7f, Color.FromArgb(150, 255, 92, 158));
            Ui.DrawSparkle(g, 1132f, 94f, 4f, Color.FromArgb(150, 255, 149, 194));
            Ui.DrawBow(g, 1140f, 768f, 10f, Color.FromArgb(150, 255, 92, 158));
        }

        private void Engine_ActiveChanged(object sender, EventArgs e)
        {
            if (IsDisposed) return;
            if (InvokeRequired)
            {
                try { BeginInvoke(new Action(UpdateActiveUi)); }
                catch (InvalidOperationException) { }
            }
            else
            {
                UpdateActiveUi();
            }
        }

        private void UpdateActiveUi()
        {
            bool on = engine.IsActive;
            pill.Active = on;
            if (on)
            {
                btnToggle.Text = Lang.T("Mettre en pause");
                btnToggle.SetColors(CGhost, CText, CGhostHover);
            }
            else
            {
                btnToggle.Text = Lang.F("Activer  ({0})", Lang.T(KeyNames.LabelOf(pauseKey, "F1")));
                btnToggle.SetColors(CAccent, CAccentInk, CAccentHover);
            }
        }

        private void StatsTimer_Tick(object sender, EventArgs e)
        {
            UpdateStatsUi();
        }

        private void UpdateStatsUi()
        {
            AimbotStats st = engine.GetStats();
            Color green = CGreen;
            Color amber = Color.FromArgb(196, 110, 30);
            Color red = Color.FromArgb(214, 51, 108);
            string pauseLabel = Lang.T(KeyNames.LabelOf(pauseKey, "F1"));
            string flyToggleLabel = Lang.T(KeyNames.LabelOf(flyToggleKey, "F2"));

            if (st.Active)
            {
                switch (st.Stage)
                {
                    case AimbotEngine.StageTarget:
                        if (st.TargetName.Length > 0)
                        {
                            lblStatus.Text = Lang.F("Cible ESP : {0}  ·  dx {1:+0.0;-0.0}   dy {2:+0.0;-0.0}", st.TargetName, st.Dx, st.Dy);
                        }
                        else
                        {
                            lblStatus.Text = Lang.F("Cible ESP verrouillée  ·  dx {0:+0.0;-0.0}   dy {1:+0.0;-0.0}", st.Dx, st.Dy);
                        }
                        lblStatus.ForeColor = green;
                        break;
                    case AimbotEngine.StageWaiting:
                        if (st.EspTargets > 0)
                        {
                            lblStatus.Text = Lang.F("{0} cible(s) ESP · maintiens {1} pour viser", st.EspTargets, Lang.T(st.ActivationLabel));
                        }
                        else
                        {
                            lblStatus.Text = Lang.F("Prêt · maintiens {0} pour viser", Lang.T(st.ActivationLabel));
                        }
                        lblStatus.ForeColor = amber;
                        break;
                    case AimbotEngine.StageNoTarget:
                        if (st.EspTargets > 0)
                        {
                            lblStatus.Text = Lang.T("Aucune cible ESP dans le champ de visée");
                            lblStatus.ForeColor = CMuted;
                        }
                        else
                        {
                            lblStatus.Text = Lang.T("Aucune cible ESP à l'écran");
                            lblStatus.ForeColor = CMuted;
                        }
                        break;
                    case AimbotEngine.StageNoGame:
                        lblStatus.Text = Lang.T("Roblox non détecté au premier plan");
                        lblStatus.ForeColor = amber;
                        break;
                    case AimbotEngine.StageAimDisabled:
                        lblStatus.Text = Lang.T("Aimbot ESP désactivé — active-le dans AIMBOT ESP");
                        lblStatus.ForeColor = amber;
                        break;
                    case AimbotEngine.StageEspOff:
                        lblStatus.Text = Lang.T("ESP mémoire désactivé — active-le dans ESP MÉMOIRE");
                        lblStatus.ForeColor = amber;
                        break;
                    case AimbotEngine.StageEspWaiting:
                        lblStatus.Text = st.EspStatus.Length > 0 ? Lang.T(st.EspStatus) : Lang.T("ESP mémoire en attente de Roblox…");
                        lblStatus.ForeColor = amber;
                        break;
                    case AimbotEngine.StageEspError:
                        lblStatus.Text = st.EspStatus.Length > 0 ? Lang.T("ESP : ") + Lang.T(st.EspStatus) : Lang.T("ESP : erreur mémoire");
                        lblStatus.ForeColor = red;
                        break;
                    default:
                        lblStatus.Text = Lang.F("Aimbot en pause · {0} pour activer", pauseLabel);
                        lblStatus.ForeColor = CMuted;
                        break;
                }
            }
            else
            {
                lblStatus.Text = Lang.F("Aimbot en pause · {0} pour activer", pauseLabel);
                lblStatus.ForeColor = CMuted;
            }

            if (!st.Active) lblHz.Text = Lang.T("En pause");
            else if (st.Hz > 0 && st.EspFps > 0)
                lblHz.Text = Lang.F("{0} Hz · ESP {1} Hz", st.Hz, st.EspFps);
            else if (st.Hz > 0)
                lblHz.Text = Lang.F("Boucle {0} Hz", st.Hz);
            else lblHz.Text = Lang.T("Boucle  — Hz");

            if (!st.EspEnabled)
            {
                lblEspStatus.Text = Lang.T("ESP désactivé");
                lblEspStatus.ForeColor = CMuted;
            }
            else if (st.EspError)
            {
                lblEspStatus.Text = st.EspStatus.Length > 0 ? Lang.T(st.EspStatus) : Lang.T("ESP : erreur mémoire");
                lblEspStatus.ForeColor = red;
            }
            else if (st.EspTargets > 0)
            {
                lblEspStatus.Text = Lang.F("{0}  ·  {1} cible(s) ESP", Lang.T(st.EspStatus), st.EspTargets);
                lblEspStatus.ForeColor = green;
            }
            else if (st.EspBound)
            {
                lblEspStatus.Text = st.EspStatus.Length > 0 ? Lang.T(st.EspStatus) : Lang.T("Mémoire OK · en attente de joueurs");
                lblEspStatus.ForeColor = amber;
            }
            else
            {
                lblEspStatus.Text = st.EspStatus.Length > 0 ? Lang.T(st.EspStatus) : Lang.T("ESP en attente de Roblox…");
                lblEspStatus.ForeColor = CMuted;
            }

            if (!st.TriggerEnabled)
            {
                lblTriggerStatus.Text = Lang.T("Trigger désactivé");
                lblTriggerStatus.ForeColor = CMuted;
            }
            else if (!st.Active)
            {
                lblTriggerStatus.Text = Lang.F("Trigger en pause · {0} pour activer", pauseLabel);
                lblTriggerStatus.ForeColor = amber;
            }
            else if (st.TriggerFiring)
            {
                lblTriggerStatus.Text = "● " + (st.TriggerStatus.Length > 0 ? Lang.T(st.TriggerStatus) : Lang.T("Trigger · tir"));
                lblTriggerStatus.ForeColor = green;
            }
            else
            {
                lblTriggerStatus.Text = st.TriggerStatus.Length > 0 ? Lang.T(st.TriggerStatus) : Lang.T("Trigger prêt");
                lblTriggerStatus.ForeColor = CMuted;
            }

            if (!st.RageEnabled)
            {
                lblRageStatus.Text = Lang.T("Ragebot désactivé");
                lblRageStatus.ForeColor = CMuted;
            }
            else if (!st.Active)
            {
                lblRageStatus.Text = Lang.F("Ragebot en pause · {0} pour activer", pauseLabel);
                lblRageStatus.ForeColor = amber;
            }
            else if (st.RageActive)
            {
                lblRageStatus.Text = (st.RageFiring ? "● " : "◆ ") + (st.RageStatus.Length > 0 ? Lang.T(st.RageStatus) : Lang.T("Ragebot · verrouillé"));
                lblRageStatus.ForeColor = green;
            }
            else
            {
                lblRageStatus.Text = st.RageStatus.Length > 0 ? Lang.T(st.RageStatus) : Lang.T("Ragebot prêt");
                lblRageStatus.ForeColor = CMuted;
            }

            if (!st.SilentEnabled)
            {
                lblSilentStatus.Text = Lang.T("Silent aim désactivé");
                lblSilentStatus.ForeColor = CMuted;
            }
            else if (st.SilentFiring || st.SilentActive)
            {
                lblSilentStatus.Text = (st.SilentFiring ? "• " : "• ") + (st.SilentStatus.Length > 0 ? Lang.T(st.SilentStatus) : Lang.T("Silent aim verrouillé"));
                lblSilentStatus.ForeColor = green;
            }
            else if (!st.Active)
            {
                lblSilentStatus.Text = Lang.F("Silent aim en pause — {0} pour activer", pauseLabel);
                lblSilentStatus.ForeColor = amber;
            }
            else
            {
                lblSilentStatus.Text = st.SilentStatus.Length > 0 ? Lang.T(st.SilentStatus) : Lang.T("Silent aim prêt");
                lblSilentStatus.ForeColor = CMuted;
            }

            if (!st.FlyEnabled)
            {
                lblFlyStatus.Text = Lang.T("Fly désactivé");
                lblFlyStatus.ForeColor = CMuted;
            }
            else if (st.FlyActive)
            {
                lblFlyStatus.Text = st.FlyStatus.Length > 0 ? Lang.T(st.FlyStatus) : Lang.T("Vol actif");
                lblFlyStatus.ForeColor = green;
            }
            else if (st.FlyBound)
            {
                lblFlyStatus.Text = st.FlyStatus.Length > 0 ? Lang.T(st.FlyStatus) : Lang.F("Vol en attente · {0} pour voler", flyToggleLabel);
                lblFlyStatus.ForeColor = amber;
            }
            else
            {
                lblFlyStatus.Text = st.FlyStatus.Length > 0 ? Lang.T(st.FlyStatus) : Lang.T("Fly en attente de Roblox…");
                lblFlyStatus.ForeColor = CMuted;
            }
        }
    }
}
