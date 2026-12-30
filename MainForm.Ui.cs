using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.Windows.Forms;

namespace RobloxExternalAimbot
{
    internal sealed class ActivationOption
    {
        public string Key;
        public string Label;

        public ActivationOption(string key, string label)
        {
            Key = key;
            Label = label;
        }

        public override string ToString()
        {
            return Label;
        }
    }

    internal sealed partial class MainForm
    {
        private enum KeyBindTarget
        {
            None,
            Pause,
            FlyToggle,
            FlyStop,
            Teleport,
            FlyForward,
            FlyBack,
            FlyLeft,
            FlyRight,
            FlyUp,
            FlyDown
        }

        private const int TabSlideMs = 190;
        private TabBar tabBar;
        private Panel tabHost;
        private Panel[] tabPages;
        private Panel currentPage;
        private System.Windows.Forms.Timer tabAnimTimer;
        private int tabAnimStart;
        private int tabSlideFrom;
        private int activeTabIndex;

        private SliderRow rowFov;
        private SliderRow rowSmooth;
        private SliderRow rowStep;
        private SliderRow rowDelay;
        private ToggleSwitch chkEspAim;
        private ToggleSwitch chkSilentAim;
        private ToggleSwitch chkFovCircle;
        private ToggleSwitch chkWallCheck;
        private ToggleSwitch chkRoblox;
        private ToggleSwitch chkHud;
        private SliderRow rowEspDist;
        private SliderRow rowEspHeight;
        private ToggleSwitch chkEspEnabled;
        private ToggleSwitch chkEspBox;
        private ToggleSwitch chkEspName;
        private ToggleSwitch chkEspDistance;
        private ToggleSwitch chkEspHealth;
        private ToggleSwitch chkEspLines;
        private ToggleSwitch chkEspSelf;
        private ToggleSwitch chkEspOnlySelected;
        private FlatButton btnEspSelect;
        private Label lblEspStatus;
        private ToggleSwitch chkFly;
        private SliderRow rowFlySpeed;
        private Label lblFlyStatus;
        private Label lblActivationHint;
        private Label lblFlyToggleLabel;
        private Label lblFlyKeysHint;
        private Label lblFlyMoveHint;
        private Label lblFlyVertHint;
        private FlatButton btnPauseKey;
        private FlatButton btnFlyToggleKey;
        private FlatButton btnFlyStopKey;
        private FlatButton btnTeleportKey;
        private FlatButton btnFlyForwardKey;
        private FlatButton btnFlyBackKey;
        private FlatButton btnFlyLeftKey;
        private FlatButton btnFlyRightKey;
        private FlatButton btnFlyUpKey;
        private FlatButton btnFlyDownKey;
        private string pauseKey = "F1";
        private string flyToggleKey = "F2";
        private string flyStopKey = "ESC";
        private string flyForwardKey = "Z";
        private string flyBackKey = "S";
        private string flyLeftKey = "Q";
        private string flyRightKey = "D";
        private string flyUpKey = "SPACE";
        private string flyDownKey = "CTRL";
        private string teleportKey = "F3";
        private KeyBindTarget captureTarget = KeyBindTarget.None;
        private string selectedPlayers = "";
        private FlatDropDown comboActivation;
        private FlatDropDown comboAimPoint;
        private readonly List<ActivationOption> activations = new List<ActivationOption>();

        private ToggleSwitch chkTrigger;
        private FlatDropDown comboTriggerKey;
        private FlatDropDown comboTriggerPoint;
        private SliderRow rowTriFov;
        private SliderRow rowTriDelay;
        private SliderRow rowTriHold;
        private SliderRow rowTriCooldown;
        private Label lblTriggerStatus;
        private string triggerKey = "ALWAYS";
        private readonly List<ActivationOption> triggerKeys = new List<ActivationOption>();

        private ToggleSwitch chkRage;
        private FlatDropDown comboRageKey;
        private FlatDropDown comboRagePoint;
        private FlatDropDown comboRagePriority;
        private SliderRow rowRageFov;
        private SliderRow rowRagePredict;
        private ToggleSwitch chkRageTeleport;
        private SliderRow rowRageTeleportDist;
        private ToggleSwitch chkRageAutoFire;
        private SliderRow rowRageFireInterval;
        private Label lblRageStatus;
        private string rageKey = "ALWAYS";
        private readonly List<ActivationOption> rageKeys = new List<ActivationOption>();

        private SliderRow rowSilentFov;
        private FlatDropDown comboSilentKey;
        private FlatDropDown comboSilentPoint;
        private FlatDropDown comboSilentPriority;
        private ToggleSwitch chkSilentWallCheck;
        private ToggleSwitch chkSilentShowFov;
        private Label lblSilentStatus;
        private ToggleSwitch chkSilentAutoFire;
        private SliderRow rowSilentHold;
        private SliderRow rowSilentCooldown;
        private ToggleSwitch chkCurveEnabled;
        private SliderRow rowCurveBend;
        private SliderRow rowCurveSpeed;
        private FlatDropDown comboCurveStyle;
        private string silentKey = "ALWAYS";
        private string curveStyle = "ARC";
        private readonly List<ActivationOption> silentKeys = new List<ActivationOption>();

        private StatusPill pill;
        private FlatDropDown comboLanguage;
        private bool languageLoading;
        private static readonly string[] LanguageCodes = new string[]
        {
            "FR", "EN", "ZH", "HI", "ES", "AR", "BN", "PT", "RU", "UR"
        };
        private static readonly string[] LanguageLabels = new string[]
        {
            "Français (FR) - French",
            "English (EN) - Anglais",
            "中文 (ZH) - Mandarin",
            "हिन्दी (HI) - Hindi",
            "Español (ES) - Espagnol",
            "العربية (AR) - Arabe",
            "বাংলা (BN) - Bengali",
            "Português (PT) - Portugais",
            "Русский (RU) - Russe",
            "اردو (UR) - Ourdou"
        };
        private FlatButton btnToggle;
        private FlatButton btnStreamproof;
        private bool streamproof;
        private FlatButton btnSave;
        private FlatButton btnReload;
        private FlatButton btnQuit;
        private FlatDropDown comboConfig;
        private FlatButton btnSaveAs;
        private FlatButton btnDelete;
        private FlatButton btnImport;
        private FlatButton btnExport;
        private Label lblStatus;
        private Label lblHz;

        private static Font F(float size, FontStyle style)
        {
            return new Font("Segoe UI", size, style);
        }

        private Label MakeLabel(Control parent, string text, int x, int y, int w, int h, Font font, Color color)
        {
            Label l = new Label();
            l.Text = text;
            l.Font = font;
            l.ForeColor = color;
            l.BackColor = (parent is CardPanel) ? Color.Transparent : parent.BackColor;
            l.Bounds = new Rectangle(x, y, w, h);
            l.AutoSize = false;
            l.UseMnemonic = false;
            parent.Controls.Add(l);
            return l;
        }

        private CardPanel MakeCard(Control parent, int x, int y, int w, int h, string title)
        {
            CardPanel c = new CardPanel();
            c.Location = new Point(x, y);
            c.Size = new Size(w, h);
            parent.Controls.Add(c);
            MakeLabel(c, title, 18, 12, w - 88, 18, F(8.25f, FontStyle.Bold), CAccent);
            return c;
        }

        private SliderRow MakeSlider(Control parent, int x, int y, int w, string label,
            double min, double max, double step, string format, string suffix)
        {
            SliderRow r = new SliderRow();
            r.Text = label;
            r.Minimum = min;
            r.Maximum = max;
            r.Step = step;
            r.Format = format;
            r.Suffix = suffix;
            r.BackColor = parent.BackColor;
            r.Bounds = new Rectangle(x, y, w, 46);
            r.ValueChanged += delegate { OnSettingChanged(); };
            parent.Controls.Add(r);
            return r;
        }

        private Panel MakePage()
        {
            Panel p = new Panel();
            p.BackColor = CBg;
            p.Bounds = new Rectangle(0, 0, 1120, 598);
            p.Visible = false;
            tabHost.Controls.Add(p);
            return p;
        }

        private void BuildUi()
        {
            Text = "Ayzen External";
            ClientSize = new Size(1160, 780);
            StartPosition = FormStartPosition.CenterScreen;
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            BackColor = CBg;
            ForeColor = CText;
            Font = F(9f, FontStyle.Regular);
            DoubleBuffered = true;
            KeyPreview = true;
            KeyDown += MainForm_KeyDown;
            Deactivate += delegate { CancelKeyCapture(); };
            try { Icon = MakeIcon(); } catch { }

            // Header
            MakeLabel(this, "AYZEN EXTERNAL", 22, 12, 320, 34, F(17f, FontStyle.Bold), CAccent);
            MakeLabel(this, "Aimbot ESP mémoire à travers les murs  ·  aucune IA  ·  Roblox FPS", 24, 44, 520, 18, F(8.75f, FontStyle.Regular), CMuted);

            pill = new StatusPill();
            pill.Location = new Point(540, 22);
            pill.Size = new Size(106, 32);
            Controls.Add(pill);

            btnToggle = new FlatButton();
            btnToggle.Bounds = new Rectangle(654, 22, 130, 32);
            btnToggle.Click += delegate { engine.SetActive(!engine.IsActive); };
            Controls.Add(btnToggle);

            // Language catalogue: 10 most spoken languages, persisted in config.ini ([Language]).
            comboLanguage = new FlatDropDown();
            comboLanguage.Name = "comboLanguage";
            comboLanguage.Font = F(8.25f, FontStyle.Regular);
            comboLanguage.Bounds = new Rectangle(792, 22, 162, 32);
            for (int i = 0; i < LanguageLabels.Length; i++) comboLanguage.AddItem(LanguageLabels[i]);
            comboLanguage.SelectedIndex = 0;
            comboLanguage.SelectedIndexChanged += ComboLanguage_SelectedIndexChanged;
            Controls.Add(comboLanguage);

            btnStreamproof = new FlatButton();
            btnStreamproof.Bounds = new Rectangle(ClientSize.Width - 24 - 174, 22, 174, 32);
            btnStreamproof.Font = F(8.5f, FontStyle.Bold);
            btnStreamproof.Click += delegate { ToggleStreamproof(); };
            Controls.Add(btnStreamproof);
            UpdateStreamproofUi();

            // Category tab bar + page host
            tabBar = new TabBar();
            tabBar.Labels = new string[] { "AIMBOT", "TRIGGERBOT", "RAGEBOT", "ESP", "FLY", "TOUCHES", "SILENT" };
            tabBar.Bounds = new Rectangle(20, 76, 1120, 34);
            tabBar.SelectedIndexChanged += TabBar_SelectedIndexChanged;
            Controls.Add(tabBar);

            tabHost = new Panel();
            tabHost.BackColor = CBg;
            tabHost.Bounds = new Rectangle(20, 118, 1120, 598);
            Controls.Add(tabHost);

            tabAnimTimer = new System.Windows.Forms.Timer();
            tabAnimTimer.Interval = 15;
            tabAnimTimer.Tick += TabAnimTimer_Tick;

            tabPages = new Panel[7];
            for (int i = 0; i < tabPages.Length; i++) tabPages[i] = MakePage();

            BuildAimbotPage(tabPages[0]);
            BuildTriggerPage(tabPages[1]);
            BuildRagePage(tabPages[2]);
            BuildEspPage(tabPages[3]);
            BuildFlyPage(tabPages[4]);
            BuildKeysPage(tabPages[5]);
            BuildSilentPage(tabPages[6]);

            // Footer
            CardPanel footer = new CardPanel();
            footer.Bounds = new Rectangle(20, 728, 1120, 40);
            Controls.Add(footer);

            lblStatus = MakeLabel(footer, "En attente de l'ESP mémoire…", 16, 10, 196, 20, F(8.75f, FontStyle.Regular), CMuted);
            lblHz = MakeLabel(footer, "Boucle  — Hz", 218, 10, 82, 20, F(8.25f, FontStyle.Regular), CMuted);
            lblHz.TextAlign = ContentAlignment.MiddleRight;

            comboConfig = new FlatDropDown();
            comboConfig.Font = F(8.25f, FontStyle.Regular);
            comboConfig.Bounds = new Rectangle(306, 5, 116, 30);
            comboConfig.SelectedIndexChanged += ComboConfig_SelectedIndexChanged;
            footer.Controls.Add(comboConfig);

            btnSaveAs = new FlatButton();
            btnSaveAs.Bounds = new Rectangle(428, 5, 114, 30);
            btnSaveAs.Text = "Sauvegarder sous";
            btnSaveAs.SetColors(CGhost, CText, CGhostHover);
            btnSaveAs.Click += BtnSaveAs_Click;
            footer.Controls.Add(btnSaveAs);

            btnDelete = new FlatButton();
            btnDelete.Bounds = new Rectangle(548, 5, 84, 30);
            btnDelete.Text = "Supprimer";
            btnDelete.SetColors(CGhost, CText, CGhostHover);
            btnDelete.Click += BtnDelete_Click;
            footer.Controls.Add(btnDelete);

            btnImport = new FlatButton();
            btnImport.Bounds = new Rectangle(638, 5, 72, 30);
            btnImport.Text = "Importer";
            btnImport.SetColors(CGhost, CText, CGhostHover);
            btnImport.Click += BtnImport_Click;
            footer.Controls.Add(btnImport);

            btnExport = new FlatButton();
            btnExport.Bounds = new Rectangle(716, 5, 72, 30);
            btnExport.Text = "Exporter";
            btnExport.SetColors(CGhost, CText, CGhostHover);
            btnExport.Click += BtnExport_Click;
            footer.Controls.Add(btnExport);

            btnSave = new FlatButton();
            btnSave.Bounds = new Rectangle(794, 5, 92, 30);
            btnSave.Text = "Enregistrer";
            btnSave.SetColors(CAccent, CAccentInk, CAccentHover);
            btnSave.Click += BtnSave_Click;
            footer.Controls.Add(btnSave);

            btnReload = new FlatButton();
            btnReload.Bounds = new Rectangle(892, 5, 86, 30);
            btnReload.Text = "Recharger";
            btnReload.SetColors(CGhost, CText, CGhostHover);
            btnReload.Click += BtnReload_Click;
            footer.Controls.Add(btnReload);

            btnQuit = new FlatButton();
            btnQuit.Bounds = new Rectangle(984, 5, 120, 30);
            btnQuit.Text = "Quitter";
            btnQuit.SetColors(CGhost, CText, CGhostHover);
            btnQuit.Click += delegate { Close(); };
            footer.Controls.Add(btnQuit);

            UpdateKeyBindUi();
            ShowTab(0, false);
        }

        // ---------------------------------------------------------------- AIMBOT
        private void BuildAimbotPage(Panel page)
        {
            CardPanel cardAim = MakeCard(page, 0, 0, 544, 300, "VISÉE");
            rowFov = MakeSlider(cardAim, 18, 40, 508, "Champ de visée (FOV)", 20, 600, 5, "0", " px");
            rowSmooth = MakeSlider(cardAim, 18, 88, 508, "Lissage de la visée", 1, 20, 0.05, "0.00", "");
            rowStep = MakeSlider(cardAim, 18, 136, 508, "Pas max par tick", 1, 150, 1, "0", " px");
            MakeLabel(cardAim, "Cible : le joueur ESP le plus proche du viseur dans le FOV.", 18, 196, 508, 16, F(8f, FontStyle.Regular), CMuted);
            MakeLabel(cardAim, "Aucune capture d'écran : la visée lit uniquement les cibles ESP.", 18, 214, 508, 16, F(8f, FontStyle.Regular), CMuted);

            chkFovCircle = new ToggleSwitch();
            chkFovCircle.BackColor = CCard;
            chkFovCircle.Location = new Point(18, 250);
            chkFovCircle.CheckedChanged += delegate { OnSettingChanged(); };
            cardAim.Controls.Add(chkFovCircle);
            MakeLabel(cardAim, "Afficher le cercle FOV autour du viseur", 66, 250, 460, 20, F(8.75f, FontStyle.Regular), CText);

            CardPanel cardIa = MakeCard(page, 560, 0, 544, 300, "AIMBOT ESP (MÉMOIRE)");
            chkEspAim = new ToggleSwitch();
            chkEspAim.BackColor = CCard;
            chkEspAim.Location = new Point(18, 40);
            chkEspAim.CheckedChanged += delegate { OnSettingChanged(); };
            cardIa.Controls.Add(chkEspAim);
            MakeLabel(cardIa, "Activer l'aimbot basé sur l'ESP", 66, 40, 460, 20, F(8.75f, FontStyle.Regular), CText);

            Label lblAimPoint = MakeLabel(cardIa, "Point de visée", 18, 92, 140, 28, F(9f, FontStyle.Regular), CText);
            lblAimPoint.TextAlign = ContentAlignment.MiddleLeft;

            comboAimPoint = new FlatDropDown();
            comboAimPoint.Font = F(9f, FontStyle.Regular);
            comboAimPoint.Bounds = new Rectangle(170, 92, 356, 28);
            comboAimPoint.AddItem("Torse (poitrine)");
            comboAimPoint.AddItem("Tête");
            comboAimPoint.SelectedIndexChanged += delegate { OnSettingChanged(); };
            cardIa.Controls.Add(comboAimPoint);

            MakeLabel(cardIa, "Source unique : les entités publiées par l'ESP mémoire.", 18, 146, 508, 16, F(8f, FontStyle.Regular), CMuted);
            MakeLabel(cardIa, "Torse : vise la poitrine du joueur (recommandé sur Rivals).", 18, 167, 508, 16, F(8f, FontStyle.Regular), CMuted);
            MakeLabel(cardIa, "Tête : vise la tête du joueur, projetée depuis sa position mémoire.", 18, 188, 508, 16, F(8f, FontStyle.Regular), CMuted);
            MakeLabel(cardIa, "Le filtre de sélection ESP s'applique aussi aux cibles de l'aimbot.", 18, 209, 508, 16, F(8f, FontStyle.Regular), CMuted);

            chkWallCheck = new ToggleSwitch();
            chkWallCheck.BackColor = CCard;
            chkWallCheck.Location = new Point(18, 242);
            chkWallCheck.CheckedChanged += delegate { OnSettingChanged(); };
            cardIa.Controls.Add(chkWallCheck);
            MakeLabel(cardIa, "Wall check : ignorer les cibles derrière un mur (aim, trigger, ESP)", 66, 242, 466, 20, F(8.5f, FontStyle.Regular), CText);

            MakeLabel(cardIa, "Le silent aim se règle dans l'onglet SILENT (indépendant de l'aimbot).", 18, 270, 508, 16, F(8f, FontStyle.Regular), CMuted);

            CardPanel cardDet = MakeCard(page, 0, 316, 544, 220, "BOUCLE & FLUX");
            rowDelay = MakeSlider(cardDet, 18, 38, 508, "Intervalle de boucle", 1, 20, 1, "0", " ms");

            chkRoblox = new ToggleSwitch();
            chkRoblox.BackColor = CCard;
            chkRoblox.Location = new Point(18, 94);
            chkRoblox.CheckedChanged += delegate { OnSettingChanged(); };
            cardDet.Controls.Add(chkRoblox);
            MakeLabel(cardDet, "Agir uniquement quand Roblox est au premier plan", 66, 94, 460, 20, F(8.75f, FontStyle.Regular), CText);
            MakeLabel(cardDet, "Lecture de l'ESP mémoire à chaque boucle, sans traitement d'image.", 18, 144, 508, 30, F(8f, FontStyle.Regular), CMuted);

            CardPanel cardAct = MakeCard(page, 560, 316, 544, 220, "DÉCLENCHEUR");
            MakeLabel(cardAct, "Touche de visée (à maintenir)", 18, 36, 300, 16, F(8.5f, FontStyle.Regular), CMuted);

            comboActivation = new FlatDropDown();
            comboActivation.Font = F(9f, FontStyle.Regular);
            comboActivation.Bounds = new Rectangle(18, 56, 356, 28);
            comboActivation.SelectedIndexChanged += delegate { OnSettingChanged(); };
            AddActivations();
            cardAct.Controls.Add(comboActivation);

            lblActivationHint = MakeLabel(cardAct, "Maintiens cette touche pour viser  ·  F1 = pause", 18, 92, 508, 16, F(8f, FontStyle.Regular), CMuted);
            lblActivationHint.AutoEllipsis = true;
            MakeLabel(cardAct, "Relâche la touche pour arrêter la visée  ·  aucune IA", 18, 108, 508, 16, F(8f, FontStyle.Regular), CMuted);

            chkHud = new ToggleSwitch();
            chkHud.BackColor = CCard;
            chkHud.Location = new Point(18, 136);
            chkHud.CheckedChanged += HudToggle_Changed;
            cardAct.Controls.Add(chkHud);
            MakeLabel(cardAct, "Afficher le HUD en jeu (overlay)", 66, 136, 460, 20, F(8.75f, FontStyle.Regular), CText);
        }

        // ------------------------------------------------------------- TRIGGERBOT
        private void BuildTriggerPage(Panel page)
        {
            CardPanel cardTrig = MakeCard(page, 0, 0, 620, 530, "TRIGGERBOT (MÉMOIRE)");

            chkTrigger = new ToggleSwitch();
            chkTrigger.BackColor = CCard;
            chkTrigger.Location = new Point(18, 42);
            chkTrigger.CheckedChanged += delegate { OnSettingChanged(); };
            cardTrig.Controls.Add(chkTrigger);
            MakeLabel(cardTrig, "Activer le triggerbot (tir auto sur cible ESP)", 66, 42, 530, 20, F(8.75f, FontStyle.Regular), CText);

            Label lblTrigKey = MakeLabel(cardTrig, "Touche d'activation", 18, 82, 200, 28, F(9f, FontStyle.Regular), CText);
            lblTrigKey.TextAlign = ContentAlignment.MiddleLeft;
            comboTriggerKey = new FlatDropDown();
            comboTriggerKey.Font = F(9f, FontStyle.Regular);
            comboTriggerKey.Bounds = new Rectangle(220, 82, 382, 28);
            comboTriggerKey.SelectedIndexChanged += delegate { OnSettingChanged(); };
            AddTriggerActivations();
            cardTrig.Controls.Add(comboTriggerKey);

            Label lblTrigPoint = MakeLabel(cardTrig, "Point visé", 18, 120, 200, 28, F(9f, FontStyle.Regular), CText);
            lblTrigPoint.TextAlign = ContentAlignment.MiddleLeft;
            comboTriggerPoint = new FlatDropDown();
            comboTriggerPoint.Font = F(9f, FontStyle.Regular);
            comboTriggerPoint.Bounds = new Rectangle(220, 120, 382, 28);
            comboTriggerPoint.AddItem("Torse (poitrine)");
            comboTriggerPoint.AddItem("Tête");
            comboTriggerPoint.SelectedIndexChanged += delegate { OnSettingChanged(); };
            cardTrig.Controls.Add(comboTriggerPoint);

            rowTriFov = MakeSlider(cardTrig, 18, 160, 584, "Champ du trigger (FOV)", 5, 400, 5, "0", " px");
            rowTriDelay = MakeSlider(cardTrig, 18, 208, 584, "Délai d'acquisition", 0, 1500, 10, "0", " ms");
            rowTriHold = MakeSlider(cardTrig, 18, 256, 584, "Durée de tir", 10, 500, 5, "0", " ms");
            rowTriCooldown = MakeSlider(cardTrig, 18, 304, 584, "Recharge entre les tirs", 20, 2000, 10, "0", " ms");

            lblTriggerStatus = MakeLabel(cardTrig, "Trigger désactivé", 18, 366, 584, 20, F(8.5f, FontStyle.Regular), CMuted);
            lblTriggerStatus.AutoEllipsis = true;

            MakeLabel(cardTrig, "Cible : le joueur hostile le plus proche du viseur dans le FOV du trigger.", 18, 400, 584, 16, F(8f, FontStyle.Regular), CMuted);
            MakeLabel(cardTrig, "Alliés, joueur local et cibles hors FOV sont ignorés.", 18, 420, 584, 16, F(8f, FontStyle.Regular), CMuted);
            MakeLabel(cardTrig, "Le clic gauche est envoyé en mémoire via SendInput, sans IA ni image.", 18, 440, 584, 16, F(8f, FontStyle.Regular), CMuted);
            MakeLabel(cardTrig, "Respecte la pause globale, les filtres ESP et le mode premier plan.", 18, 460, 584, 16, F(8f, FontStyle.Regular), CMuted);

            CardPanel cardInfo = MakeCard(page, 636, 0, 468, 530, "FONCTIONNEMENT");
            string[] lines = new string[] {
                "1. Le triggerbot lit les entités publiées par l'ESP mémoire.",
                "2. Il cherche la cible hostile la plus proche du viseur.",
                "3. Si elle entre dans le FOV du trigger, le délai court.",
                "4. À la fin du délai, un clic gauche est maintenu puis relâché.",
                "5. La recharge impose un temps mort avant le tir suivant.",
                "",
                "Réglages conseillés sur Rivals :",
                "· FOV trigger : 25 à 45 px",
                "· Délai : 60 à 100 ms",
                "· Durée de tir : 40 à 60 ms",
                "· Recharge : 120 à 200 ms",
                "",
                "Touche « Toujours actif » : le trigger tire dès qu'une cible",
                "est dans le FOV. Sinon, maintiens la touche choisie.",
                "La pause globale (F1 par défaut) coupe aussi le trigger."
            };
            for (int i = 0; i < lines.Length; i++)
            {
                MakeLabel(cardInfo, lines[i], 18, 44 + i * 22, 432, 20, F(8.5f, FontStyle.Regular), CText);
            }
        }

        // ----------------------------------------------------------------- RAGEBOT
        private void BuildRagePage(Panel page)
        {
            CardPanel cardRage = MakeCard(page, 0, 0, 620, 530, "RAGEBOT (SNAP + TÉLÉPORTATION)");

            chkRage = new ToggleSwitch();
            chkRage.BackColor = CCard;
            chkRage.Location = new Point(18, 42);
            chkRage.CheckedChanged += delegate { OnSettingChanged(); };
            cardRage.Controls.Add(chkRage);
            MakeLabel(cardRage, "Activer le ragebot (verrouillage + tir auto)", 66, 42, 530, 20, F(8.75f, FontStyle.Regular), CText);

            Label lblRageKey = MakeLabel(cardRage, "Touche d'activation", 18, 78, 200, 28, F(9f, FontStyle.Regular), CText);
            lblRageKey.TextAlign = ContentAlignment.MiddleLeft;
            comboRageKey = new FlatDropDown();
            comboRageKey.Font = F(9f, FontStyle.Regular);
            comboRageKey.Bounds = new Rectangle(220, 78, 382, 28);
            comboRageKey.SelectedIndexChanged += delegate { OnSettingChanged(); };
            AddRageActivations();
            cardRage.Controls.Add(comboRageKey);

            Label lblRagePoint = MakeLabel(cardRage, "Point visé", 18, 112, 200, 28, F(9f, FontStyle.Regular), CText);
            lblRagePoint.TextAlign = ContentAlignment.MiddleLeft;
            comboRagePoint = new FlatDropDown();
            comboRagePoint.Font = F(9f, FontStyle.Regular);
            comboRagePoint.Bounds = new Rectangle(220, 112, 382, 28);
            comboRagePoint.AddItem("Torse (poitrine)");
            comboRagePoint.AddItem("Tête");
            comboRagePoint.SelectedIndexChanged += delegate { OnSettingChanged(); };
            cardRage.Controls.Add(comboRagePoint);

            Label lblRagePriority = MakeLabel(cardRage, "Priorité de cible", 18, 146, 200, 28, F(9f, FontStyle.Regular), CText);
            lblRagePriority.TextAlign = ContentAlignment.MiddleLeft;
            comboRagePriority = new FlatDropDown();
            comboRagePriority.Font = F(9f, FontStyle.Regular);
            comboRagePriority.Bounds = new Rectangle(220, 146, 382, 28);
            comboRagePriority.AddItem("Plus proche du viseur (CROSSHAIR)");
            comboRagePriority.AddItem("Plus proche de moi (DISTANCE)");
            comboRagePriority.AddItem("Vie la plus basse (HEALTH)");
            comboRagePriority.SelectedIndexChanged += delegate { OnSettingChanged(); };
            cardRage.Controls.Add(comboRagePriority);

            rowRageFov = MakeSlider(cardRage, 18, 176, 584, "Champ du ragebot (FOV)", 20, 1000, 10, "0", " px");
            rowRagePredict = MakeSlider(cardRage, 18, 222, 584, "Prédiction de mouvement", 0, 300, 5, "0", " ms");

            chkRageTeleport = new ToggleSwitch();
            chkRageTeleport.BackColor = CCard;
            chkRageTeleport.Location = new Point(18, 270);
            chkRageTeleport.CheckedChanged += delegate { OnSettingChanged(); };
            cardRage.Controls.Add(chkRageTeleport);
            MakeLabel(cardRage, "Téléportation automatique dans le dos + alignement", 66, 270, 530, 20, F(8.75f, FontStyle.Regular), CText);

            rowRageTeleportDist = MakeSlider(cardRage, 18, 298, 584, "Distance derrière la cible", 1.5, 10, 0.5, "0.0", " studs");

            chkRageAutoFire = new ToggleSwitch();
            chkRageAutoFire.BackColor = CCard;
            chkRageAutoFire.Location = new Point(18, 350);
            chkRageAutoFire.CheckedChanged += delegate { OnSettingChanged(); };
            cardRage.Controls.Add(chkRageAutoFire);
            MakeLabel(cardRage, "Tirer automatiquement (clic gauche)", 66, 350, 530, 20, F(8.75f, FontStyle.Regular), CText);

            rowRageFireInterval = MakeSlider(cardRage, 18, 378, 584, "Intervalle des tirs", 20, 500, 5, "0", " ms");

            lblRageStatus = MakeLabel(cardRage, "Ragebot désactivé", 18, 436, 584, 20, F(8.5f, FontStyle.Regular), CMuted);
            lblRageStatus.AutoEllipsis = true;

            MakeLabel(cardRage, "Cible : joueur hostile, verrouillage instantané sans lissage.", 18, 466, 584, 16, F(8f, FontStyle.Regular), CMuted);
            MakeLabel(cardRage, "Le ragebot remplace l'aimbot et le triggerbot tant qu'il est activé.", 18, 484, 584, 16, F(8f, FontStyle.Regular), CMuted);
            MakeLabel(cardRage, "Respecte la pause globale, les filtres ESP et le wall check.", 18, 502, 584, 16, F(8f, FontStyle.Regular), CMuted);

            CardPanel cardInfo = MakeCard(page, 636, 0, 468, 530, "FONCTIONNEMENT");
            string[] lines = new string[] {
                "1. Le ragebot lit les entités publiées par l'ESP mémoire.",
                "2. Il choisit la cible selon la priorité configurée.",
                "3. Téléport. derrière : placement dans le dos puis caméra.",
                "4. Le curseur saute sur le point visé et le clic gauche pulse.",
                "5. La prédiction avance le point visé selon la vélocité.",
                "",
                "Réglages conseillés sur Rivals :",
                "· FOV ragebot : 180 à 300 px (sans téléport.)",
                "· Point : Tête",
                "· Priorité : CROSSHAIR ou DISTANCE",
                "· Prédiction : 30 à 80 ms",
                "· Intervalle : 40 à 80 ms",
                "",
                "Téléport. derrière : cible les hostiles même hors écran,",
                "puis enchaîne automatiquement sur le joueur suivant.",
                "Touche « Toujours actif » : le ragebot agit en continu.",
                "Sinon, maintiens la touche choisie pour verrouiller.",
                "La pause globale (F1 par défaut) coupe aussi le ragebot."
            };
            for (int i = 0; i < lines.Length; i++)
            {
                MakeLabel(cardInfo, lines[i], 18, 44 + i * 22, 432, 20, F(8.5f, FontStyle.Regular), CText);
            }
        }

        // -------------------------------------------------------------------- ESP
        private void BuildEspPage(Panel page)
        {
            CardPanel cardEsp = MakeCard(page, 0, 0, 1104, 330, "ESP MÉMOIRE (À TRAVERS LES MURS)");
            Label lblEspHint = MakeLabel(cardEsp, "Lecture directe des structures du jeu  ·  source unique de l'aimbot  ·  murs ignorés", 560, 12, 526, 18, F(8f, FontStyle.Regular), CMuted);
            lblEspHint.TextAlign = ContentAlignment.MiddleRight;

            chkEspEnabled = new ToggleSwitch();
            chkEspEnabled.BackColor = CCard;
            chkEspEnabled.Location = new Point(18, 40);
            chkEspEnabled.CheckedChanged += delegate { OnSettingChanged(); };
            cardEsp.Controls.Add(chkEspEnabled);
            MakeLabel(cardEsp, "Activer l'ESP mémoire", 66, 40, 420, 20, F(8.75f, FontStyle.Regular), CText);

            chkEspBox = new ToggleSwitch();
            chkEspBox.BackColor = CCard;
            chkEspBox.Location = new Point(560, 40);
            chkEspBox.CheckedChanged += delegate { OnSettingChanged(); };
            cardEsp.Controls.Add(chkEspBox);
            MakeLabel(cardEsp, "Cadre autour des joueurs", 608, 40, 420, 20, F(8.75f, FontStyle.Regular), CText);

            chkEspName = new ToggleSwitch();
            chkEspName.BackColor = CCard;
            chkEspName.Location = new Point(18, 68);
            chkEspName.CheckedChanged += delegate { OnSettingChanged(); };
            cardEsp.Controls.Add(chkEspName);
            MakeLabel(cardEsp, "Afficher le pseudo", 66, 68, 420, 20, F(8.75f, FontStyle.Regular), CText);

            chkEspDistance = new ToggleSwitch();
            chkEspDistance.BackColor = CCard;
            chkEspDistance.Location = new Point(560, 68);
            chkEspDistance.CheckedChanged += delegate { OnSettingChanged(); };
            cardEsp.Controls.Add(chkEspDistance);
            MakeLabel(cardEsp, "Afficher la distance", 608, 68, 420, 20, F(8.75f, FontStyle.Regular), CText);

            chkEspHealth = new ToggleSwitch();
            chkEspHealth.BackColor = CCard;
            chkEspHealth.Location = new Point(18, 96);
            chkEspHealth.CheckedChanged += delegate { OnSettingChanged(); };
            cardEsp.Controls.Add(chkEspHealth);
            MakeLabel(cardEsp, "Barre de vie", 66, 96, 420, 20, F(8.75f, FontStyle.Regular), CText);

            chkEspLines = new ToggleSwitch();
            chkEspLines.BackColor = CCard;
            chkEspLines.Location = new Point(560, 96);
            chkEspLines.CheckedChanged += delegate { OnSettingChanged(); };
            cardEsp.Controls.Add(chkEspLines);
            MakeLabel(cardEsp, "Lignes vers les joueurs", 608, 96, 420, 20, F(8.75f, FontStyle.Regular), CText);

            chkEspSelf = new ToggleSwitch();
            chkEspSelf.BackColor = CCard;
            chkEspSelf.Location = new Point(18, 124);
            chkEspSelf.CheckedChanged += delegate { OnSettingChanged(); };
            cardEsp.Controls.Add(chkEspSelf);
            MakeLabel(cardEsp, "Afficher mon personnage", 66, 124, 420, 20, F(8.75f, FontStyle.Regular), CText);

            chkEspOnlySelected = new ToggleSwitch();
            chkEspOnlySelected.BackColor = CCard;
            chkEspOnlySelected.Location = new Point(560, 124);
            chkEspOnlySelected.CheckedChanged += delegate { OnSettingChanged(); UpdateEspSelectButton(); };
            cardEsp.Controls.Add(chkEspOnlySelected);
            MakeLabel(cardEsp, "ESP + aimbot sur la sélection", 608, 124, 230, 20, F(8.5f, FontStyle.Regular), CText);

            btnEspSelect = new FlatButton();
            btnEspSelect.Bounds = new Rectangle(848, 121, 238, 26);
            btnEspSelect.Text = "Choisir joueurs…";
            btnEspSelect.SetColors(CGhost, CText, CGhostHover);
            btnEspSelect.Click += BtnEspSelect_Click;
            cardEsp.Controls.Add(btnEspSelect);

            rowEspDist = MakeSlider(cardEsp, 18, 164, 520, "Distance max d'affichage", 100, 2000, 50, "0", " studs");
            rowEspHeight = MakeSlider(cardEsp, 566, 164, 520, "Hauteur du cadre", 3, 10, 0.2, "0.0", " studs");

            lblEspStatus = MakeLabel(cardEsp, "ESP en attente de Roblox…", 18, 228, 1068, 20, F(8.25f, FontStyle.Regular), CMuted);
            lblEspStatus.AutoEllipsis = true;

            MakeLabel(cardEsp, "L'ESP affiche tous les joueurs hostiles du serveur ; les alliés sont masqués automatiquement.", 18, 262, 1068, 16, F(8f, FontStyle.Regular), CMuted);
            MakeLabel(cardEsp, "La sélection manuelle de joueurs remplace le filtre d'équipe automatique.", 18, 282, 1068, 16, F(8f, FontStyle.Regular), CMuted);

            CardPanel cardInfo = MakeCard(page, 0, 346, 1104, 190, "LECTURE MÉMOIRE");
            string[] lines = new string[] {
                "Les entités sont lues directement dans la mémoire du processus Roblox (aucune capture d'écran).",
                "Chaque joueur fournit sa position écran, sa distance, sa vie et son équipe pour l'ESP, l'aimbot et le triggerbot.",
                "Les cadres, noms, distances et lignes restent visibles à travers les murs tant que l'ESP est activé.",
                "Décoche « ESP + aimbot sur la sélection » pour viser tous les joueurs hostiles visibles.",
                "Les réglages sont sauvegardés dans config.ini et rechargés au démarrage."
            };
            for (int i = 0; i < lines.Length; i++)
            {
                MakeLabel(cardInfo, lines[i], 18, 44 + i * 24, 1068, 20, F(8.5f, FontStyle.Regular), CText);
            }
        }

        // -------------------------------------------------------------------- FLY
        private void BuildFlyPage(Panel page)
        {
            CardPanel cardFly = MakeCard(page, 0, 0, 1104, 320, "FLY (VOL)");

            chkFly = new ToggleSwitch();
            chkFly.BackColor = CCard;
            chkFly.Location = new Point(18, 40);
            chkFly.CheckedChanged += delegate { OnSettingChanged(); };
            cardFly.Controls.Add(chkFly);
            lblFlyToggleLabel = MakeLabel(cardFly, "Activer le fly (F2 pour voler)", 66, 40, 1000, 20, F(8.75f, FontStyle.Regular), CText);

            rowFlySpeed = MakeSlider(cardFly, 18, 82, 520, "Vitesse de vol", 10, 500, 5, "0", " studs/s");

            lblFlyKeysHint = MakeLabel(cardFly, "F2 : activer / couper le vol  ·  Échap : couper", 18, 140, 1068, 16, F(8f, FontStyle.Regular), CMuted);
            lblFlyKeysHint.AutoEllipsis = true;
            lblFlyMoveHint = MakeLabel(cardFly, "Z / Q / S / D : se déplacer selon la caméra", 18, 159, 1068, 16, F(8f, FontStyle.Regular), CMuted);
            lblFlyMoveHint.AutoEllipsis = true;
            lblFlyVertHint = MakeLabel(cardFly, "Espace : monter  ·  Ctrl : descendre", 18, 178, 1068, 16, F(8f, FontStyle.Regular), CMuted);
            lblFlyVertHint.AutoEllipsis = true;
            MakeLabel(cardFly, "Le personnage suit la direction horizontale de la caméra.", 18, 197, 1068, 16, F(8f, FontStyle.Regular), CMuted);
            MakeLabel(cardFly, "Écrit la position et l'orientation du personnage en mémoire.", 18, 216, 1068, 16, F(8f, FontStyle.Regular), CMuted);

            lblFlyStatus = MakeLabel(cardFly, "Fly en attente de Roblox…", 18, 252, 1068, 20, F(8.25f, FontStyle.Regular), CMuted);
            lblFlyStatus.AutoEllipsis = true;

            CardPanel cardInfo = MakeCard(page, 0, 336, 1104, 200, "COMMANDES DE VOL");
            string[] lines = new string[] {
                "Active le fly puis appuie sur la touche d'activation pour décoller.",
                "Les touches de déplacement et de montée/descente se règlent dans l'onglet TOUCHES.",
                "La vitesse s'applique horizontalement et verticalement à chaque tick du contrôleur de vol.",
                "La touche d'arrêt coupe immédiatement le vol, même en plein déplacement.",
                "Le fly nécessite que l'ESP mémoire soit lié au processus Roblox."
            };
            for (int i = 0; i < lines.Length; i++)
            {
                MakeLabel(cardInfo, lines[i], 18, 44 + i * 24, 1068, 20, F(8.5f, FontStyle.Regular), CText);
            }
        }

        // ---------------------------------------------------------------- TOUCHES
        private void BuildKeysPage(Panel page)
        {
            CardPanel cardKeys = MakeCard(page, 0, 0, 544, 290, "RACCOURCIS");
            MakeLabel(cardKeys, "Pause / reprise de l'aimbot", 18, 40, 220, 18, F(8.75f, FontStyle.Regular), CText);
            btnPauseKey = MakeKeyButton(cardKeys, 250, 36, 270, KeyBindTarget.Pause);
            MakeLabel(cardKeys, "Activer / couper le fly", 18, 70, 220, 18, F(8.75f, FontStyle.Regular), CText);
            btnFlyToggleKey = MakeKeyButton(cardKeys, 250, 66, 270, KeyBindTarget.FlyToggle);
            MakeLabel(cardKeys, "Couper le vol immédiatement", 18, 100, 220, 18, F(8.75f, FontStyle.Regular), CText);
            btnFlyStopKey = MakeKeyButton(cardKeys, 250, 96, 270, KeyBindTarget.FlyStop);
            MakeLabel(cardKeys, "Téléportation aléatoire", 18, 130, 220, 18, F(8.75f, FontStyle.Regular), CText);
            btnTeleportKey = MakeKeyButton(cardKeys, 250, 126, 270, KeyBindTarget.Teleport);
            MakeLabel(cardKeys, "Clique sur une touche, puis appuie sur la nouvelle touche.", 18, 166, 508, 16, F(8f, FontStyle.Regular), CMuted);
            MakeLabel(cardKeys, "Échap annule la capture sans modifier la touche.", 18, 186, 508, 16, F(8f, FontStyle.Regular), CMuted);

            CardPanel cardMove = MakeCard(page, 560, 0, 544, 290, "TOUCHES DE VOL");
            MakeMoveKey(cardMove, 18, 36, 240, "Avant", KeyBindTarget.FlyForward, out btnFlyForwardKey);
            MakeMoveKey(cardMove, 278, 36, 240, "Arrière", KeyBindTarget.FlyBack, out btnFlyBackKey);
            MakeMoveKey(cardMove, 18, 86, 240, "Gauche", KeyBindTarget.FlyLeft, out btnFlyLeftKey);
            MakeMoveKey(cardMove, 278, 86, 240, "Droite", KeyBindTarget.FlyRight, out btnFlyRightKey);
            MakeMoveKey(cardMove, 18, 136, 240, "Monter", KeyBindTarget.FlyUp, out btnFlyUpKey);
            MakeMoveKey(cardMove, 278, 136, 240, "Descendre", KeyBindTarget.FlyDown, out btnFlyDownKey);
            MakeLabel(cardMove, "AZERTY par défaut : Z / Q / S / D  ·  Espace  ·  Ctrl", 18, 196, 508, 16, F(8f, FontStyle.Regular), CMuted);

            CardPanel cardInfo = MakeCard(page, 0, 306, 1104, 230, "AIDE");
            string[] lines = new string[] {
                "Chaque bouton écoute la prochaine touche pressée et l'associe immédiatement à l'action.",
                "Les raccourcis sont sauvegardés dans config.ini (sections [Keys], [Fly] et [Activation]).",
                "La touche de pause coupe l'aimbot et le triggerbot ; le fly reste contrôlé par sa propre touche.",
                "Les touches de vol par défaut sont pensées pour un clavier AZERTY : Z/Q/S/D, Espace et Ctrl.",
                "La touche de téléportation envoie le personnage à une position aléatoire de la carte."
            };
            for (int i = 0; i < lines.Length; i++)
            {
                MakeLabel(cardInfo, lines[i], 18, 44 + i * 26, 1068, 20, F(8.5f, FontStyle.Regular), CText);
            }
        }

        // ----------------------------------------------------------------- SILENT
        private void BuildSilentPage(Panel page)
        {
            CardPanel cardSilent = MakeCard(page, 0, 0, 700, 306, "SILENT AIM (INDÉPENDANT DE L'AIMBOT)");

            chkSilentAim = new ToggleSwitch();
            chkSilentAim.BackColor = CCard;
            chkSilentAim.Location = new Point(18, 40);
            chkSilentAim.CheckedChanged += delegate { OnSettingChanged(); };
            cardSilent.Controls.Add(chkSilentAim);
            MakeLabel(cardSilent, "Silent aim : activer (indépendant de l'aimbot)", 66, 40, 616, 20, F(8.75f, FontStyle.Regular), CText);

            Label lblSilentKey = MakeLabel(cardSilent, "Touche d'activation", 18, 72, 190, 28, F(9f, FontStyle.Regular), CText);
            lblSilentKey.TextAlign = ContentAlignment.MiddleLeft;
            comboSilentKey = new FlatDropDown();
            comboSilentKey.Font = F(9f, FontStyle.Regular);
            comboSilentKey.Bounds = new Rectangle(220, 72, 462, 28);
            comboSilentKey.SelectedIndexChanged += delegate { OnSettingChanged(); };
            AddSilentActivations();
            cardSilent.Controls.Add(comboSilentKey);

            Label lblSilentPoint = MakeLabel(cardSilent, "Point visé", 18, 106, 190, 28, F(9f, FontStyle.Regular), CText);
            lblSilentPoint.TextAlign = ContentAlignment.MiddleLeft;
            comboSilentPoint = new FlatDropDown();
            comboSilentPoint.Font = F(9f, FontStyle.Regular);
            comboSilentPoint.Bounds = new Rectangle(220, 106, 462, 28);
            comboSilentPoint.AddItem("Torse (poitrine)");
            comboSilentPoint.AddItem("Tête");
            comboSilentPoint.SelectedIndexChanged += delegate { OnSettingChanged(); };
            cardSilent.Controls.Add(comboSilentPoint);

            Label lblSilentPriority = MakeLabel(cardSilent, "Priorité de cible", 18, 140, 190, 28, F(9f, FontStyle.Regular), CText);
            lblSilentPriority.TextAlign = ContentAlignment.MiddleLeft;
            comboSilentPriority = new FlatDropDown();
            comboSilentPriority.Font = F(9f, FontStyle.Regular);
            comboSilentPriority.Bounds = new Rectangle(220, 140, 462, 28);
            comboSilentPriority.AddItem("Plus proche du viseur (CROSSHAIR)");
            comboSilentPriority.AddItem("Plus proche de moi (DISTANCE)");
            comboSilentPriority.AddItem("Vie la plus basse (HEALTH)");
            comboSilentPriority.SelectedIndexChanged += delegate { OnSettingChanged(); };
            cardSilent.Controls.Add(comboSilentPriority);

            rowSilentFov = MakeSlider(cardSilent, 18, 174, 664, "Champ du silent aim (FOV)", 10, 1000, 10, "0", " px");

            chkSilentWallCheck = new ToggleSwitch();
            chkSilentWallCheck.BackColor = CCard;
            chkSilentWallCheck.Location = new Point(18, 226);
            chkSilentWallCheck.CheckedChanged += delegate { OnSettingChanged(); };
            cardSilent.Controls.Add(chkSilentWallCheck);
            MakeLabel(cardSilent, "Wall check silent : ignorer les cibles derrière un mur", 66, 226, 616, 20, F(8.5f, FontStyle.Regular), CText);

            chkSilentShowFov = new ToggleSwitch();
            chkSilentShowFov.BackColor = CCard;
            chkSilentShowFov.Location = new Point(18, 252);
            chkSilentShowFov.CheckedChanged += delegate { OnSettingChanged(); };
            cardSilent.Controls.Add(chkSilentShowFov);
            MakeLabel(cardSilent, "Afficher le cercle FOV du silent aim en jeu", 66, 252, 616, 20, F(8.5f, FontStyle.Regular), CText);

            lblSilentStatus = MakeLabel(cardSilent, "Silent aim désactivé", 18, 278, 664, 20, F(8.5f, FontStyle.Regular), CMuted);
            lblSilentStatus.AutoEllipsis = true;

            CardPanel cardShot = MakeCard(page, 0, 312, 700, 286, "TIR & BALLES COURBES DEPUIS L'ARME");

            chkSilentAutoFire = new ToggleSwitch();
            chkSilentAutoFire.BackColor = CCard;
            chkSilentAutoFire.Location = new Point(18, 38);
            chkSilentAutoFire.CheckedChanged += delegate { OnSettingChanged(); };
            cardShot.Controls.Add(chkSilentAutoFire);
            MakeLabel(cardShot, "Tirer automatiquement (sinon clic gauche manuel maintenu)", 66, 38, 616, 20, F(8.5f, FontStyle.Regular), CText);

            rowSilentHold = MakeSlider(cardShot, 18, 64, 664, "Durée d'appui par tir", 5, 500, 5, "0", " ms");
            rowSilentCooldown = MakeSlider(cardShot, 18, 110, 664, "Délai entre les tirs", 10, 2000, 10, "0", " ms");

            chkCurveEnabled = new ToggleSwitch();
            chkCurveEnabled.BackColor = CCard;
            chkCurveEnabled.Location = new Point(18, 164);
            chkCurveEnabled.CheckedChanged += delegate { OnSettingChanged(); };
            cardShot.Controls.Add(chkCurveEnabled);
            MakeLabel(cardShot, "Balles courbes depuis l'arme (tracé courbe à chaque tir)", 66, 164, 616, 20, F(8.5f, FontStyle.Regular), CText);

            Label lblCurveStyle = MakeLabel(cardShot, "Style de courbe", 18, 194, 190, 28, F(9f, FontStyle.Regular), CText);
            lblCurveStyle.TextAlign = ContentAlignment.MiddleLeft;
            comboCurveStyle = new FlatDropDown();
            comboCurveStyle.Font = F(9f, FontStyle.Regular);
            comboCurveStyle.Bounds = new Rectangle(220, 194, 462, 28);
            comboCurveStyle.AddItem("Arc (courbe simple)");
            comboCurveStyle.AddItem("Onde en S");
            comboCurveStyle.AddItem("Spirale (boucle)");
            comboCurveStyle.SelectedIndexChanged += delegate { OnSettingChanged(); };
            cardShot.Controls.Add(comboCurveStyle);

            rowCurveBend = MakeSlider(cardShot, 18, 228, 326, "Courbure", 0, 100, 5, "0", " %");
            rowCurveSpeed = MakeSlider(cardShot, 356, 228, 326, "Durée du tracé", 60, 800, 20, "0", " ms");

            CardPanel cardInfo = MakeCard(page, 716, 0, 388, 598, "FONCTIONNEMENT");
            string[] lines = new string[] {
                "1. Le silent aim lit les entités de l'ESP mémoire.",
                "2. Il choisit la cible dans son propre FOV.",
                "3. La caméra vise la cible le temps du clic,",
                "   puis reprend sa position exacte.",
                "4. Le curseur visible ne bouge jamais.",
                "",
                "Indépendant de l'aimbot :",
                "• fonctionne même si l'aimbot est coupé,",
                "  désactivé ou sans touche d'activation ;",
                "• touche propre (ALWAYS par défaut) ;",
                "• FOV, point visé, priorité et wall check",
                "  dédiés ;",
                "• cadence réglable : appui puis délai.",
                "",
                "Balles courbes depuis l'arme :",
                "• chaque tir trace une courbe qui part de",
                "  l'arme (bas-droite de la vue) jusqu'à",
                "  la cible ;",
                "• styles : arc, onde en S, spirale ;",
                "• courbure 0 % = trait droit.",
                "",
                "Le ragebot reste prioritaire : quand il est",
                "activé, le silent aim attend.",
                "La pause globale (F1 par défaut) coupe",
                "aussi le silent aim."
            };
            for (int i = 0; i < lines.Length; i++)
            {
                MakeLabel(cardInfo, lines[i], 18, 40 + i * 21, 352, 20, F(8.25f, FontStyle.Regular), CText);
            }
        }

        // ------------------------------------------------------------------- TABS
        private void TabBar_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (tabBar == null) return;
            ShowTab(tabBar.SelectedIndex, true);
        }

        private void ShowTab(int index, bool animate)
        {
            if (tabPages == null || index < 0 || index >= tabPages.Length) return;
            Panel next = tabPages[index];
            if (next == null) return;
            Panel prev = currentPage;
            int oldIndex = activeTabIndex;
            activeTabIndex = index;
            if (prev != null && prev != next) prev.Visible = false;
            next.Visible = true;
            next.Bounds = new Rectangle(0, 0, tabHost.Width, tabHost.Height);
            if (animate && prev != null && prev != next)
            {
                int dir = index > oldIndex ? 1 : -1;
                tabSlideFrom = dir * 36;
                next.Location = new Point(tabSlideFrom, 0);
                tabAnimStart = Environment.TickCount;
                if (tabAnimTimer != null)
                {
                    tabAnimTimer.Stop();
                    tabAnimTimer.Start();
                }
            }
            else
            {
                next.Location = new Point(0, 0);
                if (tabAnimTimer != null) tabAnimTimer.Stop();
            }
            currentPage = next;
            if (tabBar != null && tabBar.SelectedIndex != index) tabBar.SelectedIndex = index;
            if (!animate && tabBar != null) tabBar.SnapPill();
        }

        private void TabAnimTimer_Tick(object sender, EventArgs e)
        {
            if (currentPage == null || currentPage.IsDisposed)
            {
                if (tabAnimTimer != null) tabAnimTimer.Stop();
                return;
            }
            int elapsed = unchecked(Environment.TickCount - tabAnimStart);
            if (elapsed >= TabSlideMs)
            {
                currentPage.Location = new Point(0, 0);
                if (tabAnimTimer != null) tabAnimTimer.Stop();
                return;
            }
            double t = elapsed / (double)TabSlideMs;
            int x = (int)Math.Round(tabSlideFrom * (1.0 - Ui.EaseOut(t)));
            currentPage.Location = new Point(x, 0);
        }

        private void AddActivations()
        {
            AddActivation("RMB", "Clic droit  (RMB)");
            AddActivation("LMB", "Clic gauche  (LMB)");
            AddActivation("MMB", "Molette  (MMB)");
            AddActivation("XBUTTON1", "Souris X1");
            AddActivation("XBUTTON2", "Souris X2");
            AddActivation("LALT", "Alt gauche");
            AddActivation("RALT", "Alt droit");
            AddActivation("LSHIFT", "Shift gauche");
            AddActivation("RSHIFT", "Shift droit");
            AddActivation("LCTRL", "Ctrl gauche");
            AddActivation("RCTRL", "Ctrl droit");
            AddActivation("SPACE", "Espace");
            AddActivation("CAPS", "Caps Lock");
            AddActivation("ALWAYS", "Toujours actif");
        }

        private void AddActivation(string key, string label)
        {
            activations.Add(new ActivationOption(key, label));
            comboActivation.AddItem(label);
        }

        private void AddTriggerActivations()
        {
            AddTriggerActivation("ALWAYS", "Toujours actif");
            AddTriggerActivation("RMB", "Clic droit  (RMB)");
            AddTriggerActivation("LMB", "Clic gauche  (LMB)");
            AddTriggerActivation("MMB", "Molette  (MMB)");
            AddTriggerActivation("XBUTTON1", "Souris X1");
            AddTriggerActivation("XBUTTON2", "Souris X2");
            AddTriggerActivation("LALT", "Alt gauche");
            AddTriggerActivation("RALT", "Alt droit");
            AddTriggerActivation("LSHIFT", "Shift gauche");
            AddTriggerActivation("RSHIFT", "Shift droit");
            AddTriggerActivation("LCTRL", "Ctrl gauche");
            AddTriggerActivation("RCTRL", "Ctrl droit");
            AddTriggerActivation("SPACE", "Espace");
            AddTriggerActivation("CAPS", "Caps Lock");
            for (int i = 1; i <= 12; i++)
            {
                string fk = "F" + i.ToString(CultureInfo.InvariantCulture);
                AddTriggerActivation(fk, fk);
            }
        }

        private void AddTriggerActivation(string key, string label)
        {
            triggerKeys.Add(new ActivationOption(key, label));
            comboTriggerKey.AddItem(label);
        }

        private void AddRageActivations()
        {
            AddRageActivation("ALWAYS", "Toujours actif");
            AddRageActivation("RMB", "Clic droit  (RMB)");
            AddRageActivation("LMB", "Clic gauche  (LMB)");
            AddRageActivation("MMB", "Molette  (MMB)");
            AddRageActivation("XBUTTON1", "Souris X1");
            AddRageActivation("XBUTTON2", "Souris X2");
            AddRageActivation("LALT", "Alt gauche");
            AddRageActivation("RALT", "Alt droit");
            AddRageActivation("LSHIFT", "Shift gauche");
            AddRageActivation("RSHIFT", "Shift droit");
            AddRageActivation("LCTRL", "Ctrl gauche");
            AddRageActivation("RCTRL", "Ctrl droit");
            AddRageActivation("SPACE", "Espace");
            AddRageActivation("CAPS", "Caps Lock");
            for (int i = 1; i <= 12; i++)
            {
                string fk = "F" + i.ToString(CultureInfo.InvariantCulture);
                AddRageActivation(fk, fk);
            }
        }

        private void AddRageActivation(string key, string label)
        {
            rageKeys.Add(new ActivationOption(key, label));
            comboRageKey.AddItem(label);
        }

        private void AddSilentActivations()
        {
            AddSilentActivation("ALWAYS", "Toujours actif");
            AddSilentActivation("RMB", "Clic droit  (RMB)");
            AddSilentActivation("LMB", "Clic gauche  (LMB)");
            AddSilentActivation("MMB", "Molette  (MMB)");
            AddSilentActivation("XBUTTON1", "Souris X1");
            AddSilentActivation("XBUTTON2", "Souris X2");
            AddSilentActivation("LALT", "Alt gauche");
            AddSilentActivation("RALT", "Alt droit");
            AddSilentActivation("LSHIFT", "Shift gauche");
            AddSilentActivation("RSHIFT", "Shift droit");
            AddSilentActivation("LCTRL", "Ctrl gauche");
            AddSilentActivation("RCTRL", "Ctrl droit");
            AddSilentActivation("SPACE", "Espace");
            AddSilentActivation("CAPS", "Caps Lock");
            for (int i = 1; i <= 12; i++)
            {
                string fk = "F" + i.ToString(CultureInfo.InvariantCulture);
                AddSilentActivation(fk, fk);
            }
        }

        private void AddSilentActivation(string key, string label)
        {
            silentKeys.Add(new ActivationOption(key, label));
            comboSilentKey.AddItem(label);
        }

        private FlatButton MakeKeyButton(Control parent, int x, int y, int w, KeyBindTarget target)
        {
            FlatButton b = new FlatButton();
            b.Bounds = new Rectangle(x, y, w, 26);
            b.Font = F(8.5f, FontStyle.Bold);
            b.Text = "";
            b.SetColors(CGhost, CText, CGhostHover);
            b.Click += delegate { StartKeyCapture(target, b); };
            parent.Controls.Add(b);
            return b;
        }

        private void MakeMoveKey(Control parent, int x, int y, int w, string label, KeyBindTarget target, out FlatButton button)
        {
            MakeLabel(parent, label, x, y, w, 15, F(8f, FontStyle.Regular), CMuted);
            button = MakeKeyButton(parent, x, y + 15, w, target);
        }

        private void StartKeyCapture(KeyBindTarget target, FlatButton button)
        {
            if (captureTarget == target)
            {
                CancelKeyCapture();
                return;
            }
            captureTarget = target;
            UpdateKeyBindUi();
        }

        private void CancelKeyCapture()
        {
            if (captureTarget == KeyBindTarget.None) return;
            captureTarget = KeyBindTarget.None;
            UpdateKeyBindUi();
        }

        private void MainForm_KeyDown(object sender, KeyEventArgs e)
        {
            if (captureTarget == KeyBindTarget.None) return;
            e.Handled = true;
            e.SuppressKeyPress = true;
            HandleKeyBindCapture(e.KeyCode);
        }

        internal void HandleKeyBindCapture(Keys key)
        {
            if (captureTarget == KeyBindTarget.None) return;
            string name = KeyFromKeys(key);
            if (name == null) return;
            KeyBindTarget target = captureTarget;
            captureTarget = KeyBindTarget.None;
            switch (target)
            {
                case KeyBindTarget.Pause: pauseKey = name; break;
                case KeyBindTarget.FlyToggle: flyToggleKey = name; break;
                case KeyBindTarget.FlyStop: flyStopKey = name; break;
                case KeyBindTarget.Teleport: teleportKey = name; break;
                case KeyBindTarget.FlyForward: flyForwardKey = name; break;
                case KeyBindTarget.FlyBack: flyBackKey = name; break;
                case KeyBindTarget.FlyLeft: flyLeftKey = name; break;
                case KeyBindTarget.FlyRight: flyRightKey = name; break;
                case KeyBindTarget.FlyUp: flyUpKey = name; break;
                case KeyBindTarget.FlyDown: flyDownKey = name; break;
            }
            UpdateKeyBindUi();
            OnSettingChanged();
        }

        private static string KeyFromKeys(Keys key)
        {
            int code = (int)(key & Keys.KeyCode);
            if (code >= (int)Keys.A && code <= (int)Keys.Z) return ((char)('A' + code - (int)Keys.A)).ToString();
            if (code >= (int)Keys.D0 && code <= (int)Keys.D9) return ((char)('0' + code - (int)Keys.D0)).ToString();
            if (code >= (int)Keys.NumPad0 && code <= (int)Keys.NumPad9)
                return "NUMPAD" + (code - (int)Keys.NumPad0).ToString(CultureInfo.InvariantCulture);
            if (code >= (int)Keys.F1 && code <= (int)Keys.F12)
                return "F" + (code - (int)Keys.F1 + 1).ToString(CultureInfo.InvariantCulture);
            switch ((Keys)code)
            {
                case Keys.Escape: return "ESC";
                case Keys.Space: return "SPACE";
                case Keys.Tab: return "TAB";
                case Keys.Enter: return "ENTER";
                case Keys.Back: return "BACKSPACE";
                case Keys.Insert: return "INSERT";
                case Keys.Delete: return "DELETE";
                case Keys.Home: return "HOME";
                case Keys.End: return "END";
                case Keys.PageUp: return "PAGEUP";
                case Keys.PageDown: return "PAGEDOWN";
                case Keys.Up: return "UP";
                case Keys.Down: return "DOWN";
                case Keys.Left: return "LEFT";
                case Keys.Right: return "RIGHT";
                case Keys.CapsLock: return "CAPS";
                case Keys.ShiftKey: return "SHIFT";
                case Keys.LShiftKey: return "LSHIFT";
                case Keys.RShiftKey: return "RSHIFT";
                case Keys.ControlKey: return "CTRL";
                case Keys.LControlKey: return "LCTRL";
                case Keys.RControlKey: return "RCTRL";
                case Keys.Menu: return "ALT";
                case Keys.LMenu: return "LALT";
                case Keys.RMenu: return "RALT";
                case Keys.Multiply: return "NUMPADMULTIPLY";
                case Keys.Add: return "NUMPADADD";
                case Keys.Subtract: return "NUMPADSUBTRACT";
                case Keys.Decimal: return "NUMPADDECIMAL";
                case Keys.Divide: return "NUMPADDIVIDE";
            }
            if (code > 0 && code < 0xFF) return "VK_" + code.ToString("X2", CultureInfo.InvariantCulture);
            return null;
        }

        private void SetKeyButton(FlatButton button, string key, string fallback, KeyBindTarget target)
        {
            if (button == null) return;
            if (captureTarget == target)
            {
                button.Text = Lang.T("Appuie sur une touche…");
                button.SetColors(CAccent, CAccentInk, CAccentHover);
            }
            else
            {
                button.Text = Lang.T(KeyNames.LabelOf(key, fallback));
                button.SetColors(CGhost, CText, CGhostHover);
            }
        }

        private void UpdateKeyBindUi()
        {
            SetKeyButton(btnPauseKey, pauseKey, "F1", KeyBindTarget.Pause);
            SetKeyButton(btnFlyToggleKey, flyToggleKey, "F2", KeyBindTarget.FlyToggle);
            SetKeyButton(btnFlyStopKey, flyStopKey, "ESC", KeyBindTarget.FlyStop);
            SetKeyButton(btnTeleportKey, teleportKey, "F3", KeyBindTarget.Teleport);
            SetKeyButton(btnFlyForwardKey, flyForwardKey, "Z", KeyBindTarget.FlyForward);
            SetKeyButton(btnFlyBackKey, flyBackKey, "S", KeyBindTarget.FlyBack);
            SetKeyButton(btnFlyLeftKey, flyLeftKey, "Q", KeyBindTarget.FlyLeft);
            SetKeyButton(btnFlyRightKey, flyRightKey, "D", KeyBindTarget.FlyRight);
            SetKeyButton(btnFlyUpKey, flyUpKey, "SPACE", KeyBindTarget.FlyUp);
            SetKeyButton(btnFlyDownKey, flyDownKey, "CTRL", KeyBindTarget.FlyDown);

            string pause = Lang.T(KeyNames.LabelOf(pauseKey, "F1"));
            string toggle = Lang.T(KeyNames.LabelOf(flyToggleKey, "F2"));
            string stop = Lang.T(KeyNames.LabelOf(flyStopKey, "ESC"));
            string fwd = Lang.T(KeyNames.LabelOf(flyForwardKey, "Z"));
            string back = Lang.T(KeyNames.LabelOf(flyBackKey, "S"));
            string left = Lang.T(KeyNames.LabelOf(flyLeftKey, "Q"));
            string right = Lang.T(KeyNames.LabelOf(flyRightKey, "D"));
            string up = Lang.T(KeyNames.LabelOf(flyUpKey, "SPACE"));
            string down = Lang.T(KeyNames.LabelOf(flyDownKey, "CTRL"));

            if (lblActivationHint != null) lblActivationHint.Text = Lang.F("Maintiens cette touche pour viser  ·  {0} = pause", pause);
            if (lblFlyToggleLabel != null) lblFlyToggleLabel.Text = Lang.F("Activer le fly ({0} pour voler)", toggle);
            if (lblFlyKeysHint != null) lblFlyKeysHint.Text = Lang.F("{0} : activer / couper le vol  ·  {1} : couper", toggle, stop);
            if (lblFlyMoveHint != null) lblFlyMoveHint.Text = Lang.F("{0} / {1} / {2} / {3} : se déplacer selon la caméra", fwd, left, back, right);
            if (lblFlyVertHint != null) lblFlyVertHint.Text = Lang.F("{0} : monter  ·  {1} : descendre", up, down);

            if (pill != null && btnToggle != null) UpdateActiveUi();
        }

        private void UpdateStreamproofUi()
        {
            if (btnStreamproof == null) return;
            if (streamproof)
            {
                btnStreamproof.Text = Lang.T("Streamproof : activé");
                btnStreamproof.SetColors(CAccent, CAccentInk, CAccentHover);
            }
            else
            {
                btnStreamproof.Text = Lang.T("Streamproof : désactivé");
                btnStreamproof.SetColors(CGhost, CText, CGhostHover);
            }
        }

        private static Icon MakeIcon()
        {
            using (Bitmap bmp = new Bitmap(32, 32))
            {
                using (Graphics g = Graphics.FromImage(bmp))
                {
                    g.SmoothingMode = SmoothingMode.AntiAlias;
                    g.Clear(Color.FromArgb(255, 239, 246));
                    Ui.DrawKitty(g, 16f, 17f, 26f, 255);
                }
                return Icon.FromHandle(bmp.GetHicon());
            }
        }
    }
}
