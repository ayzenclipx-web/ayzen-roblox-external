using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace RobloxExternalAimbot
{
    // Modal picker for the ESP allow-list. The roster comes straight from the Roblox
    // Players service, i.e. the same list the in-game Tab leaderboard shows.
    internal sealed class EspSelectForm : Form
    {
        private static readonly Color CBg = Color.FromArgb(255, 239, 246);
        private static readonly Color CCard = Color.FromArgb(255, 250, 252);
        private static readonly Color CText = Color.FromArgb(86, 48, 70);
        private static readonly Color CMuted = Color.FromArgb(184, 124, 152);
        private static readonly Color CAccentSoft = Color.FromArgb(255, 149, 194);
        private static readonly Color CAccent = Color.FromArgb(255, 92, 158);
        private static readonly Color CAccentInk = Color.FromArgb(255, 255, 255);
        private static readonly Color CAccentHover = Color.FromArgb(255, 122, 180);
        private static readonly Color CGhost = Color.FromArgb(255, 228, 239);
        private static readonly Color CGhostHover = Color.FromArgb(255, 208, 227);

        private readonly AimbotEngine engine;
        private readonly HashSet<string> selected = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<int, CheckBox> teamHeaders = new Dictionary<int, CheckBox>();
        private readonly Dictionary<int, List<string>> teamNames = new Dictionary<int, List<string>>();
        private readonly Dictionary<int, List<CheckBox>> teamBoxes = new Dictionary<int, List<CheckBox>>();

        private readonly CheckBox chkAll = new CheckBox();
        private readonly Label lblHint = new Label();
        private readonly Label lblCount = new Label();
        private readonly Panel listPanel = new Panel();
        private readonly FlatButton btnOk = new FlatButton();
        private readonly FlatButton btnCancel = new FlatButton();
        private readonly Timer refreshTimer = new Timer();
        private readonly Timer fadeTimer = new Timer();
        private const int FadeMs = 180;
        private int fadeStartTick;

        private List<EspPlayerInfo> lastRoster = new List<EspPlayerInfo>();
        private string lastSignature = "";
        private bool onlySelected;
        private bool building;

        public EspSelectForm(AimbotEngine engine, Settings current)
        {
            this.engine = engine;
            onlySelected = current.EspOnlySelected;
            List<string> preset = Settings.SplitSelectedPlayers(current.EspSelectedPlayers);
            for (int i = 0; i < preset.Count; i++) selected.Add(preset[i]);

            Text = "Sélection ESP — joueurs du Tab";
            ClientSize = new Size(444, 548);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.CenterParent;
            BackColor = CBg;
            ForeColor = CText;
            Font = new Font("Segoe UI", 9f, FontStyle.Regular);

            Label title = new Label();
            title.Text = "SÉLECTION ESP (JOUEURS / ÉQUIPES)";
            title.Font = new Font("Segoe UI", 10.5f, FontStyle.Bold);
            title.ForeColor = CText;
            title.BackColor = CBg;
            title.Bounds = new Rectangle(18, 14, 408, 22);
            Controls.Add(title);

            chkAll.Text = "ESP sur tous les joueurs (aucun filtre)";
            chkAll.Font = new Font("Segoe UI", 9f, FontStyle.Bold);
            chkAll.ForeColor = CText;
            chkAll.BackColor = CBg;
            chkAll.AutoSize = false;
            chkAll.Bounds = new Rectangle(18, 44, 408, 22);
            chkAll.Checked = !onlySelected;
            chkAll.CheckedChanged += ChkAll_Changed;
            Controls.Add(chkAll);

            lblHint.Text = "Décoche « Tous les joueurs », puis coche les joueurs ou l'en-tête d'une équipe à afficher et viser. La liste vient du Tab Roblox (Players).";
            lblHint.ForeColor = CMuted;
            lblHint.BackColor = CBg;
            lblHint.Font = new Font("Segoe UI", 8.25f, FontStyle.Regular);
            lblHint.AutoSize = false;
            lblHint.Bounds = new Rectangle(18, 70, 408, 32);
            Controls.Add(lblHint);

            listPanel.Bounds = new Rectangle(18, 108, 408, 352);
            listPanel.BackColor = CCard;
            listPanel.BorderStyle = BorderStyle.FixedSingle;
            listPanel.AutoScroll = true;
            listPanel.Enabled = onlySelected;
            Controls.Add(listPanel);

            lblCount.ForeColor = CMuted;
            lblCount.BackColor = CBg;
            lblCount.Font = new Font("Segoe UI", 8.25f, FontStyle.Regular);
            lblCount.AutoSize = false;
            lblCount.Bounds = new Rectangle(18, 466, 408, 18);
            Controls.Add(lblCount);

            btnOk.Text = "Valider";
            btnOk.Font = new Font("Segoe UI", 8.75f, FontStyle.Bold);
            btnOk.SetColors(CAccent, CAccentInk, CAccentHover);
            btnOk.Bounds = new Rectangle(290, 496, 136, 30);
            btnOk.DialogResult = DialogResult.OK;
            Controls.Add(btnOk);

            btnCancel.Text = "Annuler";
            btnCancel.Font = new Font("Segoe UI", 8.75f, FontStyle.Bold);
            btnCancel.SetColors(CGhost, CText, CGhostHover);
            btnCancel.Bounds = new Rectangle(186, 496, 96, 30);
            btnCancel.DialogResult = DialogResult.Cancel;
            Controls.Add(btnCancel);

            AcceptButton = btnOk;
            CancelButton = btnCancel;

            refreshTimer.Interval = 400;
            refreshTimer.Tick += delegate { RefreshRoster(); };
            refreshTimer.Start();
            fadeTimer.Interval = 15;
            fadeTimer.Tick += FadeTimer_Tick;
            Lang.Apply(this);
            RefreshRoster();
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            NativeMethods.ApplyPinkTitleBar(Handle);
            Streamproof.ApplyIfEnabled(Handle);
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            if (IsDisposed) return;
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

        public bool OnlySelected { get { return onlySelected; } }

        public string SelectedPlayers
        {
            get
            {
                List<string> list = new List<string>(selected);
                list.Sort(StringComparer.OrdinalIgnoreCase);
                return Settings.NormalizeSelectedPlayers("|" + string.Join("|", list.ToArray()) + "|");
            }
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            refreshTimer.Stop();
            refreshTimer.Dispose();
            fadeTimer.Stop();
            fadeTimer.Dispose();
            base.OnFormClosed(e);
        }

        private void ChkAll_Changed(object sender, EventArgs e)
        {
            if (building) return;
            onlySelected = !chkAll.Checked;
            listPanel.Enabled = onlySelected;
            UpdateCount();
        }

        private void RefreshRoster()
        {
            AimbotStats st = engine.GetStats();
            List<EspPlayerInfo> roster = st.EspPlayers;
            if (roster == null) roster = new List<EspPlayerInfo>();

            List<EspPlayerInfo> sorted = new List<EspPlayerInfo>(roster);
            sorted.Sort(ComparePlayers);
            string sig = BuildSignature(sorted);
            if (sig == lastSignature) return;
            lastSignature = sig;
            lastRoster = sorted;
            BuildRows(sorted);
        }

        private static int ComparePlayers(EspPlayerInfo a, EspPlayerInfo b)
        {
            int c = a.Team.CompareTo(b.Team);
            if (c != 0) return c;
            string sa = a.DisplayName.Length > 0 ? a.DisplayName : a.Name;
            string sb = b.DisplayName.Length > 0 ? b.DisplayName : b.Name;
            return string.Compare(sa, sb, StringComparison.OrdinalIgnoreCase);
        }

        private static string BuildSignature(List<EspPlayerInfo> sorted)
        {
            System.Text.StringBuilder sb = new System.Text.StringBuilder();
            for (int i = 0; i < sorted.Count; i++)
            {
                EspPlayerInfo p = sorted[i];
                sb.Append(p.Name).Append('|').Append(p.Team).Append('|')
                  .Append(p.IsLocal ? '1' : '0').Append('|')
                  .Append(p.HasCharacter ? '1' : '0').Append(';');
            }
            return sb.ToString();
        }

        private void BuildRows(List<EspPlayerInfo> sorted)
        {
            building = true;
            for (int i = 0; i < listPanel.Controls.Count; i++) listPanel.Controls[i].Dispose();
            listPanel.Controls.Clear();
            teamHeaders.Clear();
            teamNames.Clear();
            teamBoxes.Clear();

            if (sorted.Count == 0)
            {
                Label empty = new Label();
                empty.Text = Lang.T("Aucun joueur détecté pour l'instant.\r\nEntre dans une partie / ouvre le Tab Roblox, la liste se remplit toute seule.");
                empty.ForeColor = CMuted;
                empty.BackColor = CCard;
                empty.Font = new Font("Segoe UI", 9f, FontStyle.Regular);
                empty.Bounds = new Rectangle(14, 18, 360, 56);
                listPanel.Controls.Add(empty);
                building = false;
                UpdateCount();
                return;
            }

            // Group by team while preserving the team-sorted order.
            List<int> teams = new List<int>();
            Dictionary<int, List<EspPlayerInfo>> groups = new Dictionary<int, List<EspPlayerInfo>>();
            for (int i = 0; i < sorted.Count; i++)
            {
                EspPlayerInfo p = sorted[i];
                if (!groups.ContainsKey(p.Team))
                {
                    groups[p.Team] = new List<EspPlayerInfo>();
                    teams.Add(p.Team);
                }
                groups[p.Team].Add(p);
            }

            int y = 8;
            for (int t = 0; t < teams.Count; t++)
            {
                int team = teams[t];
                List<EspPlayerInfo> members = groups[team];
                List<string> names = new List<string>();
                List<CheckBox> boxes = new List<CheckBox>();
                for (int m = 0; m < members.Count; m++) names.Add(members[m].Name);
                teamNames[team] = names;
                teamBoxes[team] = boxes;

                CheckBox head = new CheckBox();
                head.Text = Lang.F("ÉQUIPE {0}  ·  {1} joueur(s)  ·  tout cocher", team.ToString(), members.Count.ToString());
                head.Font = new Font("Segoe UI", 9f, FontStyle.Bold);
                head.ForeColor = CAccentSoft;
                head.BackColor = CCard;
                head.AutoSize = false;
                head.Bounds = new Rectangle(8, y, 368, 24);
                int capturedTeam = team;
                head.Click += delegate
                {
                    bool target = head.Checked;
                    List<string> list = teamNames[capturedTeam];
                    for (int k = 0; k < list.Count; k++)
                    {
                        if (target) selected.Add(list[k]);
                        else selected.Remove(list[k]);
                    }
                    building = true;
                    List<CheckBox> teamChecks = teamBoxes[capturedTeam];
                    for (int k = 0; k < teamChecks.Count; k++) teamChecks[k].Checked = target;
                    building = false;
                    UpdateHeaderStates();
                    UpdateCount();
                };
                teamHeaders[team] = head;
                listPanel.Controls.Add(head);
                y += 26;

                for (int m = 0; m < members.Count; m++)
                {
                    EspPlayerInfo p = members[m];
                    CheckBox cb = new CheckBox();
                    string label = p.DisplayName.Length > 0 ? p.DisplayName : p.Name;
                    if (!string.Equals(p.DisplayName, p.Name, StringComparison.OrdinalIgnoreCase))
                        label += "  (@" + p.Name + ")";
                    if (p.IsLocal) label += "  ·  " + Lang.T("moi");
                    if (!p.HasCharacter) label += "  ·  " + Lang.T("hors partie");
                    cb.Text = label;
                    cb.Font = new Font("Segoe UI", 9f, FontStyle.Regular);
                    cb.ForeColor = CText;
                    cb.BackColor = CCard;
                    cb.AutoSize = false;
                    cb.Bounds = new Rectangle(28, y, 344, 22);
                    cb.Checked = selected.Contains(p.Name);
                    string capturedName = p.Name;
                    cb.CheckedChanged += delegate
                    {
                        if (building) return;
                        if (cb.Checked) selected.Add(capturedName);
                        else selected.Remove(capturedName);
                        UpdateHeaderStates();
                        UpdateCount();
                    };
                    boxes.Add(cb);
                    listPanel.Controls.Add(cb);
                    y += 24;
                }
                y += 5;
            }

            UpdateHeaderStates();
            building = false;
            UpdateCount();
        }

        private void UpdateHeaderStates()
        {
            foreach (KeyValuePair<int, CheckBox> kv in teamHeaders)
            {
                List<string> names = teamNames[kv.Key];
                bool all = names.Count > 0;
                for (int i = 0; i < names.Count; i++)
                {
                    if (!selected.Contains(names[i])) { all = false; break; }
                }
                kv.Value.Checked = all;
            }
        }

        private void UpdateCount()
        {
            int onRoster = 0;
            for (int i = 0; i < lastRoster.Count; i++)
            {
                if (selected.Contains(lastRoster[i].Name)) onRoster++;
            }
            if (onlySelected)
            {
                lblCount.Text = Lang.F("Filtre actif : {0} joueur(s) sélectionné(s) sur {1} — total coché {2}", onRoster.ToString(), lastRoster.Count.ToString(), selected.Count.ToString());
            }
            else
            {
                lblCount.Text = Lang.F("Aucun filtre : tous les joueurs sont affichés — {0} coché(s) en réserve", selected.Count.ToString());
            }
        }
    }
}
