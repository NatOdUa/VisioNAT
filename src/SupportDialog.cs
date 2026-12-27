using System;
using System.Diagnostics;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace VisioNAT
{
    public class SupportDialog : DpiDialog
    {
        [DllImport("dwmapi.dll")]
        private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int attrValue, int attrSize);

        private readonly ThemeDefinition theme;
        private DarkButton btnClose, btnCatAll, btnCatFiat, btnCatCrypto;
        private int activeCategory = 0; // 0=All, 1=Fiat/Links, 2=Crypto
        private Panel pnlCards;
        private Label lblDesc, lblWarn;

        public SupportDialog(ThemeDefinition currentTheme = null)
        {
            this.theme = currentTheme ?? ThemeManager.CurrentTheme;
            this.Text = BuildInfo.DisplayName + " — " + Localization.Tr("SupportTitle");
            this.ClientSize = new Size(540, 480);
            this.MinimumSize = new Size(460, 340);
            this.StartPosition = FormStartPosition.CenterParent;
            this.FormBorderStyle = FormBorderStyle.Sizable;
            this.MaximizeBox = false;
            this.MinimizeBox = false;
            this.BackColor = theme.WindowBack;
            this.ForeColor = theme.TextPrimary;
            this.Font = UiFontCache.Get("Segoe UI", 9f);

            BuildUI();
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            try
            {
                int darkMode = theme.IsDark ? 1 : 0;
                DwmSetWindowAttribute(this.Handle, 20, ref darkMode, sizeof(int));
                DwmSetWindowAttribute(this.Handle, 19, ref darkMode, sizeof(int));
                int cornerPref = 2; // DWMWCP_ROUND (Windows 11)
                DwmSetWindowAttribute(this.Handle, 33, ref cornerPref, sizeof(int));

                if (theme.IsDark)
                {
                    int captionColor = (theme.HeaderBack.R) | (theme.HeaderBack.G << 8) | (theme.HeaderBack.B << 16);
                    DwmSetWindowAttribute(this.Handle, 35, ref captionColor, sizeof(int));
                    int textColor = (theme.TextPrimary.R) | (theme.TextPrimary.G << 8) | (theme.TextPrimary.B << 16);
                    DwmSetWindowAttribute(this.Handle, 36, ref textColor, sizeof(int));
                }
            }
            catch { }
            UiFontCache.ApplyScrollTheme(pnlCards, theme.IsDark);
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            LayoutCards();
            if (btnClose != null) btnClose.Focus();
        }

        private void BuildUI()
        {
            Panel pnlHeader = new Panel
            {
                Dock = DockStyle.Top,
                Size = new Size(540, 128),
                BackColor = theme.HeaderBack
            };

            Label lblTitle = new Label
            {
                Text = BuildInfo.DisplayName + " · MIT",
                Font = UiFontCache.Get("Segoe UI", 12f, FontStyle.Bold),
                ForeColor = theme.Accent,
                Location = new Point(16, 10),
                AutoSize = true
            };

            lblDesc = new Label
            {
                Text = Localization.Tr("SupportDesc"),
                Font = UiFontCache.Get("Segoe UI", 8.25f, FontStyle.Regular),
                ForeColor = theme.TextSecondary,
                Location = new Point(16, 36),
                Size = new Size(504, 28),
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
            };

            lblWarn = new Label
            {
                Text = Localization.Tr("UiSupportCryptoWarn"),
                Font = UiFontCache.Get("Segoe UI", 7.75f, FontStyle.Italic),
                ForeColor = theme.TextMuted,
                Location = new Point(16, 65),
                Size = new Size(504, 20),
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
            };

            int catX = 16;
            btnCatAll = CreateCategoryTab(Localization.Tr("SupportCatAll"), ref catX, 92, 0);
            btnCatFiat = CreateCategoryTab(Localization.Tr("SupportCatFiat"), ref catX, 92, 1);
            btnCatCrypto = CreateCategoryTab(Localization.Tr("SupportCatCrypto"), ref catX, 92, 2);

            pnlHeader.Controls.Add(lblTitle);
            pnlHeader.Controls.Add(lblDesc);
            pnlHeader.Controls.Add(lblWarn);
            pnlHeader.Controls.Add(btnCatAll);
            pnlHeader.Controls.Add(btnCatFiat);
            pnlHeader.Controls.Add(btnCatCrypto);
            UpdateCategoryStyles();

            Panel pnlFooter = new Panel
            {
                Dock = DockStyle.Bottom,
                Size = new Size(540, 48),
                BackColor = theme.WindowBack
            };

            Label lblEcosystem = new Label
            {
                Text = ProjectInfo.Publisher + " · " + BuildInfo.InformationalVersion + " · " +
                    string.Format(Localization.Tr("UiSupportDestinationsCount"), SupportDestinations.All.Length),
                Font = UiFontCache.Get("Segoe UI", 8f),
                ForeColor = theme.TextMuted,
                Location = new Point(16, 16),
                AutoSize = true
            };
            pnlFooter.Controls.Add(lblEcosystem);

            btnClose = new DarkButton
            {
                Text = Localization.Tr("Close"),
                Size = new Size(110, 30),
                Location = new Point(414, 9),
                Anchor = AnchorStyles.Top | AnchorStyles.Right,
                Cursor = Cursors.Hand,
                TabIndex = 0
            };
            btnClose.ApplyTheme(theme);
            btnClose.Click += delegate { this.Close(); };
            pnlFooter.Controls.Add(btnClose);
            CancelButton = btnClose;
            btnClose.DialogResult = DialogResult.Cancel;

            pnlCards = new Panel
            {
                Dock = DockStyle.Fill,
                Size = new Size(540, 304),
                AutoScroll = false,
                BackColor = theme.WindowBack
            };

            PopulateCards();

            pnlCards.SizeChanged += delegate { LayoutCards(); };
            this.Controls.Add(pnlCards);
            this.Controls.Add(pnlFooter);
            this.Controls.Add(pnlHeader);
            AttachCustomChrome();
            LayoutCards();
        }

        private DarkButton CreateCategoryTab(string text, ref int x, int y, int cat)
        {
            Font f = UiFontCache.Get("Segoe UI", 8.25f, FontStyle.Bold);
            int measured = TextRenderer.MeasureText(text ?? "", f, new Size(int.MaxValue, int.MaxValue), TextFormatFlags.NoPadding | TextFormatFlags.SingleLine).Width;
            int w = Math.Max(72, measured + 22);
            var b = new DarkButton
            {
                Text = text,
                Location = new Point(x, y),
                Size = new Size(w, 26),
                Font = f,
                Cursor = Cursors.Hand
            };
            x += w + 6;
            b.Click += delegate
            {
                activeCategory = cat;
                UpdateCategoryStyles();
                PopulateCards();
                LayoutCards();
            };
            return b;
        }

        private void UpdateCategoryStyles()
        {
            DarkButton[] tabs = { btnCatAll, btnCatFiat, btnCatCrypto };
            for (int i = 0; i < tabs.Length; i++)
            {
                if (tabs[i] == null) continue;
                tabs[i].ApplyTheme(theme);
                if (i == activeCategory)
                {
                    tabs[i].BorderColor = theme.Accent;
                    tabs[i].ForeColor = UiContrast.Readable(theme.Accent, tabs[i].NormalColor);
                    tabs[i].NormalColor = theme.IsDark ? Color.FromArgb(24, 34, 54) : Color.FromArgb(224, 236, 255);
                }
            }
        }

        private static string LocalizeAssetTag(string assets)
        {
            if (assets == "Instant") return Localization.Tr("SupportAssetInstant");
            return assets;
        }

        private void PopulateCards()
        {
            if (pnlCards == null || pnlCards.IsDisposed) return;
            pnlCards.SuspendLayout();
            pnlCards.AutoScrollPosition = Point.Empty;
            UiFontCache.DisposeChildren(pnlCards);
            int y = 8;
            if (activeCategory != 2 && ProjectInfo.IsAllowedLink(ProjectInfo.Website))
            {
                AddEntryCard(pnlCards, Localization.Tr("ProjectWebsite"), "HTTPS", ProjectInfo.LocalizedWebsite(Localization.CurrentLanguage), theme.Accent, ref y, true, null);
                AddEntryCard(pnlCards, Localization.Tr("ProjectSupport"), "HTTPS", ProjectInfo.LocalizedSupport(Localization.CurrentLanguage), theme.Accent, ref y, true, null);
            }

            foreach (SupportDestination dest in SupportDestinations.All)
            {
                bool isService = dest.IsUrl;
                if (activeCategory == 1 && !isService) continue;
                if (activeCategory == 2 && isService) continue;
                Color tagColor = isService ? theme.Accent : theme.AccentSecondary;
                AddEntryCard(pnlCards, dest.Title, LocalizeAssetTag(dest.Assets), dest.Value, tagColor, ref y, false, null);
            }
            pnlCards.ResumeLayout(true);
        }

        private void LayoutCards()
        {
            if (pnlCards == null || pnlCards.IsDisposed || pnlCards.Controls.Count == 0) return;
            int scrollY = pnlCards.AutoScroll ? pnlCards.AutoScrollPosition.Y : 0;
            int gap = DialogPixels(6);
            int padTop = DialogPixels(8);
            int contentH = padTop;
            foreach (Control card in pnlCards.Controls)
                contentH += card.Height + gap;
            contentH += DialogPixels(4);

            int usableW = UiFontCache.BeginVerticalLayout(pnlCards, contentH, DialogDpi);
            int marginX = DialogPixels(12);
            int cardW = Math.Max(DialogPixels(280), usableW - marginX * 2);
            int y = padTop + scrollY;
            foreach (Control card in pnlCards.Controls)
            {
                card.Anchor = AnchorStyles.Top | AnchorStyles.Left;
                card.Location = new Point(marginX, y);
                card.Width = cardW;
                y += card.Height + gap;
            }
            UiFontCache.EndVerticalLayout(pnlCards, contentH);
            UiFontCache.ApplyScrollTheme(pnlCards, theme.IsDark);
        }

        private void AddEntryCard(Panel parent, string title, string assets, string address, Color tagColor, ref int y, bool allowOpenUrl, string extraNote)
        {
            if (string.IsNullOrWhiteSpace(address) || (allowOpenUrl && !ProjectInfo.IsAllowedLink(address))) return;
            bool hasNote = !string.IsNullOrEmpty(extraNote);
            int cardHeight = hasNote ? 68 : 52;
            Panel card = new Panel
            {
                Location = new Point(12, y),
                Size = new Size(494, cardHeight),
                Anchor = AnchorStyles.Top | AnchorStyles.Left,
                BackColor = theme.CardBack
            };

            card.Paint += delegate(object s, PaintEventArgs e)
            {
                using (Pen p = new Pen(theme.CardBorder))
                {
                    e.Graphics.DrawRectangle(p, 0, 0, card.Width - 1, card.Height - 1);
                }
            };

            Panel tag = new Panel
            {
                Location = new Point(0, 0),
                Size = new Size(4, cardHeight),
                BackColor = tagColor
            };
            card.Controls.Add(tag);

            string copyLabel = Localization.Tr("UiSupportCopyAddr");
            string copiedLabel = Localization.Tr("UiSupportCopied");
            Font copyFont = UiFontCache.Get("Segoe UI", 7.75f, FontStyle.Bold);
            Font openFont = UiFontCache.Get("Segoe UI", 7.75f);
            int wCopy = TextRenderer.MeasureText(copyLabel, copyFont, new Size(int.MaxValue, int.MaxValue), TextFormatFlags.NoPadding | TextFormatFlags.SingleLine).Width;
            int wCopied = TextRenderer.MeasureText(copiedLabel, copyFont, new Size(int.MaxValue, int.MaxValue), TextFormatFlags.NoPadding | TextFormatFlags.SingleLine).Width;
            int copyBtnW = Math.Max(76, Math.Max(wCopy, wCopied) + 18);
            string openLabel = Localization.Tr("ProjectOpen");
            int openBtnW = allowOpenUrl ? Math.Max(68, TextRenderer.MeasureText(openLabel, openFont, new Size(int.MaxValue, int.MaxValue), TextFormatFlags.NoPadding | TextFormatFlags.SingleLine).Width + 16) : 0;
            const int cardDefaultW = 494;
            int openLeft = cardDefaultW - 12 - openBtnW;
            int copyLeft = (allowOpenUrl ? openLeft - 8 : cardDefaultW - 12) - copyBtnW;
            int textW = Math.Max(140, copyLeft - 24);

            string headerText = string.IsNullOrEmpty(assets) ? title : (title + "  —  " + assets);
            Label lblName = new Label
            {
                Text = headerText,
                Font = UiFontCache.Get("Segoe UI", 8.25f, FontStyle.Bold),
                ForeColor = theme.TextPrimary,
                Location = new Point(12, 6),
                Size = new Size(textW, 17),
                AutoEllipsis = true,
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
            };
            card.Controls.Add(lblName);

            TextBox txtAddress = new TextBox
            {
                Text = address,
                AccessibleName = headerText,
                ReadOnly = true,
                Location = new Point(12, 25),
                Size = new Size(textW, 18),
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right,
                BackColor = theme.ControlBack,
                ForeColor = theme.Accent,
                BorderStyle = BorderStyle.None,
                Font = UiFontCache.Get("Consolas", 8.5f),
                TabStop = false
            };
            card.Controls.Add(txtAddress);

            if (hasNote)
            {
                Label lblNote = new Label
                {
                    Text = extraNote,
                    Font = UiFontCache.Get("Segoe UI", 7.5f, FontStyle.Italic),
                    ForeColor = theme.TextSecondary,
                    Location = new Point(12, 46),
                    Size = new Size(textW, 16),
                    AutoEllipsis = true,
                    Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
                };
                card.Controls.Add(lblNote);
            }

            DarkButton btnCopy = new DarkButton
            {
                Text = copyLabel,
                AccessibleName = copyLabel + " " + title,
                Size = new Size(copyBtnW, 26),
                Location = new Point(copyLeft, 13),
                Anchor = AnchorStyles.Top | AnchorStyles.Right,
                Cursor = Cursors.Hand,
                Font = copyFont
            };
            btnCopy.ApplyTheme(theme);

            string addrToCopy = address;
            btnCopy.Click += delegate
            {
                try
                {
                    Clipboard.SetText(addrToCopy);
                    btnCopy.Text = copiedLabel;
                    btnCopy.ApplyTheme(theme, isSuccess: true);
                }
                catch { }
            };
            card.Controls.Add(btnCopy);

            if (allowOpenUrl)
            {
                DarkButton btnOpen = new DarkButton
                {
                    Text = openLabel,
                    AccessibleName = openLabel + " " + title,
                    Size = new Size(openBtnW, 26),
                    Location = new Point(openLeft, 13),
                    Anchor = AnchorStyles.Top | AnchorStyles.Right,
                    Cursor = Cursors.Hand,
                    Font = openFont
                };
                btnOpen.ApplyTheme(theme);
                btnOpen.Click += delegate
                {
                    if (!ProjectInfo.IsAllowedLink(address)) return;
                    try { Process.Start(new ProcessStartInfo(address) { UseShellExecute = true }); }
                    catch (Exception ex) { lblWarn.Text = ex.Message; lblWarn.ForeColor = Color.Orange; }
                };
                card.Controls.Add(btnOpen);
            }

            parent.Controls.Add(card);
            y += cardHeight + 6;
        }
    }
}
