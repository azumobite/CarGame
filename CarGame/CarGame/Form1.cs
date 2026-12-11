using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace CarGame
{
    public partial class Form1 : Form
    {
        private enum GameState { Menu, Garage, Playing, GameOver }
        private GameState currentState = GameState.Menu;

        private struct Particle
        {
            public float X;
            public float Y;
            public float Vx;
            public float Vy;
            public float Size;
            public int Life;
            public int MaxLife;
            public Color Color;
        }

        private System.Windows.Forms.Timer? gameTimer;
        private int score = 0;
        private int highScore = 0;
        private int totalCoins = 600;
        private int sessionCoins = 0;
        private int roadSpeed = 12;
        private int carSpeed = 13;
        private int animTick = 0;
        private bool goLeft, goRight;

        private int selectedCarSkin = 0;
        private int previewCarSkin = 0;
        private bool[] unlockedSkins = { true, false, false };
        private int[] skinCosts = { 0, 500, 1000 };
        private readonly string[] carNames =
        {
            "1. Бизнес Седан (Sport)",
            "2. Трековый Суперкар (GT)",
            "3. Тяжелый Пикап (4x4)"
        };

        private Bitmap[]? playerSprites;
        private Bitmap[]? enemySprites;
        private Bitmap? coinSprite;

        private Rectangle playerRect;
        private Rectangle enemy1Rect;
        private Rectangle enemy2Rect;
        private bool enemy2Active = false;
        private int enemy1Skin = 0;
        private int enemy2Skin = 1;
        private Rectangle coinRect;

        private Label? lblScore;
        private Label? lblRunCoins;
        private Label? lblCoins;
        private Label? lblTitle;
        private Button? btnPlay;
        private Button? btnGarage;
        private Button? btnBack;
        private Button? btnBuyOrSelect;
        private Label? lblGarageInfo;
        private Panel? gameOverPanel;

        private readonly List<Particle> particles = new List<Particle>();
        private readonly Random rand = new Random();

        public Form1()
        {
            InitSprites();
            SetupWindow();
            ShowMenu();
        }

        private void InitSprites()
        {
            playerSprites = new Bitmap[3];
            enemySprites = new Bitmap[3];
            for (int i = 0; i < 3; i++)
            {
                playerSprites[i] = CreateCarImage(i, true);
                enemySprites[i] = CreateCarImage(i, false);
            }
            coinSprite = CreateCoinImage();
        }

        private void SetupWindow()
        {
            this.WindowState = FormWindowState.Maximized;
            this.FormBorderStyle = FormBorderStyle.None;
            this.BackColor = Color.FromArgb(15, 23, 42);
            this.DoubleBuffered = true;
            this.KeyPreview = true;

            this.KeyDown += Form1_KeyDown;
            this.KeyUp += Form1_KeyUp;
            this.Paint += Form1_Paint;

            gameTimer = new System.Windows.Forms.Timer
            {
                Interval = 20
            };
            gameTimer.Tick += MainGameTimerEvent;
        }

        private void Form1_Paint(object? sender, PaintEventArgs e)
        {
            int screenW = this.ClientSize.Width;
            int screenH = this.ClientSize.Height;
            if (screenW <= 2 || screenH <= 2) return;

            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            if (currentState == GameState.Menu || currentState == GameState.Garage)
            {
                using var bgBrush = new LinearGradientBrush(
                    new Rectangle(0, 0, screenW, screenH),
                    Color.FromArgb(10, 15, 28),
                    Color.FromArgb(30, 41, 59),
                    35f);
                g.FillRectangle(bgBrush, 0, 0, screenW, screenH);

                DrawAmbientGlow(g, screenW * 0.2f, screenH * 0.25f, 260, Color.FromArgb(24, 56, 189, 248));
                DrawAmbientGlow(g, screenW * 0.82f, screenH * 0.72f, 280, Color.FromArgb(22, 16, 185, 129));
                return;
            }

            if (currentState != GameState.Playing && currentState != GameState.GameOver) return;

            int roadW = 440;
            int roadX = (screenW - roadW) / 2;

            using (var grassBrush = new LinearGradientBrush(
                new Point(0, 0), new Point(screenW, 0),
                Color.FromArgb(13, 94, 88),
                Color.FromArgb(19, 136, 124)))
            {
                if (roadX > 0) g.FillRectangle(grassBrush, 0, 0, roadX, screenH);
                int rightGrassX = roadX + roadW;
                if (screenW - rightGrassX > 0) g.FillRectangle(grassBrush, rightGrassX, 0, screenW - rightGrassX, screenH);
            }

            using (var sideShadow = new SolidBrush(Color.FromArgb(55, 2, 6, 23)))
            {
                g.FillRectangle(sideShadow, roadX - 16, 0, 16, screenH);
                g.FillRectangle(sideShadow, roadX + roadW, 0, 16, screenH);
            }

            using (var roadBrush = new LinearGradientBrush(
                new Point(roadX, 0), new Point(roadX + roadW, 0),
                Color.FromArgb(39, 49, 66),
                Color.FromArgb(51, 65, 85)))
            {
                g.FillRectangle(roadBrush, roadX, 0, roadW, screenH);
            }

            using (var trackLine = new Pen(Color.FromArgb(25, 255, 255, 255), 1))
            {
                g.DrawLine(trackLine, roadX + 55, 0, roadX + 55, screenH);
                g.DrawLine(trackLine, roadX + 165, 0, roadX + 165, screenH);
                g.DrawLine(trackLine, roadX + 275, 0, roadX + 275, screenH);
                g.DrawLine(trackLine, roadX + 385, 0, roadX + 385, screenH);
            }

            int borderOffset = (score * roadSpeed) % 40;
            bool altColor = ((score * roadSpeed) / 40) % 2 == 0;
            for (int y = -40 + borderOffset; y < screenH + 20; y += 20)
            {
                Color c = altColor ? Color.FromArgb(225, 29, 72) : Color.FromArgb(241, 245, 249);
                using var b = new SolidBrush(c);
                g.FillRectangle(b, roadX - 9, y, 9, 20);
                g.FillRectangle(b, roadX + roadW, y, 9, 20);
                altColor = !altColor;
            }

            using (var edgePen = new Pen(Color.FromArgb(180, 226, 232, 240), 2))
            {
                g.DrawLine(edgePen, roadX + 4, 0, roadX + 4, screenH);
                g.DrawLine(edgePen, roadX + roadW - 4, 0, roadX + roadW - 4, screenH);
            }

            int lineOffset = (score * roadSpeed) % 60;
            using (var linePen = new Pen(Color.FromArgb(220, 241, 245, 249), 4))
            {
                linePen.DashStyle = DashStyle.Dash;
                g.DrawLine(linePen, roadX + 110, -60 + lineOffset, roadX + 110, screenH);
                g.DrawLine(linePen, roadX + 220, -60 + lineOffset, roadX + 220, screenH);
                g.DrawLine(linePen, roadX + 330, -60 + lineOffset, roadX + 330, screenH);
            }

            int decorOffset = (score * roadSpeed) % 150;
            for (int y = -150 + decorOffset; y < screenH + 150; y += 150)
            {
                DrawRoadSidePost(g, roadX - 36, y);
                DrawRoadSidePost(g, roadX + roadW + 18, y);
            }

            DrawDropShadow(g, coinRect.X + 4, coinRect.Y + coinRect.Height - 4, coinRect.Width - 8, 10, 65);
            DrawDropShadow(g, enemy1Rect.X + 6, enemy1Rect.Y + 14, enemy1Rect.Width - 8, enemy1Rect.Height - 10, 85);
            if (enemy2Active)
            {
                DrawDropShadow(g, enemy2Rect.X + 6, enemy2Rect.Y + 14, enemy2Rect.Width - 8, enemy2Rect.Height - 10, 85);
            }

            DrawHeadlightCone(g, playerRect.X + playerRect.Width / 2, playerRect.Y + 4);
            DrawDropShadow(g, playerRect.X + 6, playerRect.Y + 14, playerRect.Width - 8, playerRect.Height - 10, 95);

            if (coinSprite != null)
            {
                float pulse = 1.0f + 0.08f * (float)Math.Sin(animTick * 0.25);
                int drawW = (int)(coinRect.Width * pulse);
                int drawX = coinRect.X + (coinRect.Width - drawW) / 2;
                g.DrawImage(coinSprite, drawX, coinRect.Y, drawW, coinRect.Height);
            }

            if (enemySprites != null)
            {
                g.DrawImage(enemySprites[enemy1Skin], enemy1Rect);
                if (enemy2Active)
                {
                    g.DrawImage(enemySprites[enemy2Skin], enemy2Rect);
                }
            }

            if (playerSprites != null)
            {
                g.DrawImage(playerSprites[selectedCarSkin], playerRect);
            }

            DrawParticles(g);
        }

        private void DrawAmbientGlow(Graphics g, float cx, float cy, float radius, Color color)
        {
            using var path = new GraphicsPath();
            path.AddEllipse(cx - radius, cy - radius, radius * 2, radius * 2);
            using var pgb = new PathGradientBrush(path)
            {
                CenterColor = color,
                SurroundColors = new[] { Color.Transparent }
            };
            g.FillPath(pgb, path);
        }

        private void DrawDropShadow(Graphics g, int x, int y, int w, int h, int alpha)
        {
            using var shadowBrush = new SolidBrush(Color.FromArgb(alpha, 2, 6, 23));
            using var path = new GraphicsPath();
            path.AddRoundedRectangle(new Rectangle(x, y, Math.Max(8, w), Math.Max(8, h)), 12);
            g.FillPath(shadowBrush, path);
        }

        private void DrawHeadlightCone(Graphics g, int carCenterX, int frontY)
        {
            Point[] conePoints =
            {
                new Point(carCenterX - 20, frontY),
                new Point(carCenterX + 20, frontY),
                new Point(carCenterX + 75, frontY - 140),
                new Point(carCenterX - 75, frontY - 140)
            };

            using var coneBrush = new LinearGradientBrush(
                new Point(carCenterX, frontY),
                new Point(carCenterX, frontY - 140),
                Color.FromArgb(65, 186, 230, 253),
                Color.FromArgb(0, 186, 230, 253));
            g.FillPolygon(coneBrush, conePoints);
        }

        private void DrawRoadSidePost(Graphics g, int x, int y)
        {
            using var postBrush = new SolidBrush(Color.FromArgb(148, 163, 184));
            g.FillRectangle(postBrush, x, y, 7, 42);
            using var darkCap = new SolidBrush(Color.FromArgb(30, 41, 59));
            g.FillRectangle(darkCap, x - 1, y, 9, 6);
            g.FillEllipse(Brushes.Gold, x - 3, y + 8, 13, 13);
        }

        private void DrawParticles(Graphics g)
        {
            foreach (var p in particles)
            {
                float ratio = Math.Max(0f, (float)p.Life / Math.Max(1, p.MaxLife));
                int alpha = (int)(255 * ratio);
                using var b = new SolidBrush(Color.FromArgb(alpha, p.Color));
                g.FillEllipse(b, p.X - p.Size / 2f, p.Y - p.Size / 2f, p.Size, p.Size);
            }
        }

        private void SpawnParticles(float x, float y, Color baseColor, int count)
        {
            for (int i = 0; i < count; i++)
            {
                double angle = rand.NextDouble() * Math.PI * 2;
                float speed = 1.5f + (float)(rand.NextDouble() * 6.5);
                int maxLife = rand.Next(14, 28);
                particles.Add(new Particle
                {
                    X = x,
                    Y = y,
                    Vx = (float)Math.Cos(angle) * speed,
                    Vy = (float)Math.Sin(angle) * speed - 1.5f,
                    Size = rand.Next(4, 9),
                    Life = maxLife,
                    MaxLife = maxLife,
                    Color = baseColor
                });
            }
        }

        private void UpdateParticles()
        {
            for (int i = particles.Count - 1; i >= 0; i--)
            {
                var p = particles[i];
                p.X += p.Vx;
                p.Y += p.Vy;
                p.Vy += 0.25f;
                p.Life--;
                if (p.Life <= 0)
                {
                    particles.RemoveAt(i);
                }
                else
                {
                    particles[i] = p;
                }
            }
        }

        private Bitmap CreateCarImage(int skinId, bool isPlayer)
        {
            Bitmap bmp = new Bitmap(64, 110);
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;

                Color mainColor;
                Color accentColor;

                if (skinId == 0)
                {
                    mainColor = isPlayer ? Color.FromArgb(37, 99, 235) : Color.FromArgb(220, 38, 38);
                    accentColor = isPlayer ? Color.FromArgb(147, 197, 253) : Color.FromArgb(252, 165, 165);

                    DrawWheels(g, 8, 22, 22, 68, 24);

                    using var body = new GraphicsPath();
                    body.AddRoundedRectangle(new Rectangle(8, 8, 48, 94), 14);
                    using var grad = new LinearGradientBrush(new Point(8, 8), new Point(56, 102), mainColor, ControlPaint.Dark(mainColor, 0.35f));
                    g.FillPath(grad, body);
                    using var outline = new Pen(Color.FromArgb(15, 23, 42), 2);
                    g.DrawPath(outline, body);

                    using var glass = new SolidBrush(Color.FromArgb(215, 15, 23, 42));
                    using var glassPath = new GraphicsPath();
                    glassPath.AddRoundedRectangle(new Rectangle(13, 25, 38, 60), 8);
                    g.FillPath(glass, glassPath);

                    using var roofBrush = new SolidBrush(ControlPaint.Light(mainColor, 0.12f));
                    using var roofPath = new GraphicsPath();
                    roofPath.AddRoundedRectangle(new Rectangle(15, 45, 34, 26), 6);
                    g.FillPath(roofBrush, roofPath);

                    using var highlight = new Pen(Color.FromArgb(120, accentColor), 2);
                    g.DrawLine(highlight, 22, 14, 42, 14);
                }
                else if (skinId == 1)
                {
                    mainColor = isPlayer ? Color.FromArgb(16, 185, 129) : Color.FromArgb(168, 85, 247);
                    accentColor = isPlayer ? Color.FromArgb(110, 231, 183) : Color.FromArgb(216, 180, 254);

                    DrawWheels(g, 7, 20, 22, 68, 24);

                    using var body = new GraphicsPath();
                    body.AddPolygon(new[]
                    {
                        new Point(18, 6), new Point(46, 6), new Point(58, 24),
                        new Point(58, 98), new Point(6, 98), new Point(6, 24)
                    });
                    using var grad = new LinearGradientBrush(new Point(6, 6), new Point(58, 98), ControlPaint.Light(mainColor, 0.1f), ControlPaint.Dark(mainColor, 0.4f));
                    g.FillPath(grad, body);
                    using var outline = new Pen(Color.FromArgb(15, 23, 42), 2);
                    g.DrawPath(outline, body);

                    using var stripe = new SolidBrush(Color.FromArgb(150, accentColor));
                    g.FillRectangle(stripe, 29, 8, 6, 88);

                    using var cabin = new SolidBrush(Color.FromArgb(225, 15, 23, 42));
                    g.FillPolygon(cabin, new[]
                    {
                        new Point(15, 30), new Point(49, 30), new Point(45, 76), new Point(19, 76)
                    });

                    using var wing = new SolidBrush(Color.FromArgb(15, 23, 42));
                    g.FillRectangle(wing, 6, 89, 52, 8);
                }
                else
                {
                    mainColor = isPlayer ? Color.FromArgb(245, 158, 11) : Color.FromArgb(100, 116, 139);
                    accentColor = isPlayer ? Color.FromArgb(253, 230, 138) : Color.FromArgb(203, 213, 225);

                    DrawWheels(g, 5, 18, 25, 66, 25);

                    using var body = new GraphicsPath();
                    body.AddRoundedRectangle(new Rectangle(6, 7, 52, 96), 8);
                    using var grad = new LinearGradientBrush(new Point(6, 7), new Point(58, 103), mainColor, ControlPaint.Dark(mainColor, 0.35f));
                    g.FillPath(grad, body);
                    using var outline = new Pen(Color.FromArgb(15, 23, 42), 2);
                    g.DrawPath(outline, body);

                    using var glass = new SolidBrush(Color.FromArgb(220, 15, 23, 42));
                    g.FillRectangle(glass, 11, 24, 42, 16);

                    using var bed = new SolidBrush(ControlPaint.Dark(mainColor, 0.22f));
                    g.FillRectangle(bed, 12, 50, 40, 44);
                    using var bedBorder = new Pen(accentColor, 1);
                    g.DrawRectangle(bedBorder, 12, 50, 40, 44);
                }

                if (isPlayer)
                {
                    g.FillEllipse(Brushes.Cyan, 11, 4, 11, 6);
                    g.FillEllipse(Brushes.Cyan, 42, 4, 11, 6);
                    using var tailLight = new SolidBrush(Color.FromArgb(239, 68, 68));
                    g.FillRectangle(tailLight, 11, 98, 12, 5);
                    g.FillRectangle(tailLight, 41, 98, 12, 5);
                }
                else
                {
                    using var brakeLight = new SolidBrush(Color.FromArgb(248, 113, 113));
                    g.FillRectangle(brakeLight, 11, 98, 13, 6);
                    g.FillRectangle(brakeLight, 40, 98, 13, 6);
                    g.FillEllipse(Brushes.LightYellow, 12, 4, 9, 5);
                    g.FillEllipse(Brushes.LightYellow, 43, 4, 9, 5);
                }
            }
            return bmp;
        }

        private void DrawWheels(Graphics g, int xOffset, int frontY, int frontH, int rearY, int rearH)
        {
            using var tireBrush = new SolidBrush(Color.FromArgb(15, 23, 42));
            g.FillRectangle(tireBrush, xOffset, frontY, 7, frontH);
            g.FillRectangle(tireBrush, 64 - xOffset - 7, frontY, 7, frontH);
            g.FillRectangle(tireBrush, xOffset, rearY, 7, rearH);
            g.FillRectangle(tireBrush, 64 - xOffset - 7, rearY, 7, rearH);
        }

        private Bitmap CreateCoinImage()
        {
            Bitmap bmp = new Bitmap(34, 34);
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                using var outerGrad = new LinearGradientBrush(
                    new Point(2, 2), new Point(32, 32),
                    Color.FromArgb(253, 224, 71),
                    Color.FromArgb(202, 138, 4));
                g.FillEllipse(outerGrad, 2, 2, 30, 30);

                using var innerRing = new Pen(Color.FromArgb(254, 249, 195), 2);
                g.DrawEllipse(innerRing, 5, 5, 24, 24);

                using var border = new Pen(Color.FromArgb(120, 53, 15), 1.5f);
                g.DrawEllipse(border, 2, 2, 30, 30);

                using var font = new Font("Segoe UI", 14, FontStyle.Bold);
                SizeF textSize = g.MeasureString("$", font);
                g.DrawString("$", font, Brushes.SaddleBrown, (34 - textSize.Width) / 2f, (34 - textSize.Height) / 2f - 1);
            }
            return bmp;
        }

        private void ShowMenu()
        {
            gameTimer?.Stop();
            particles.Clear();
            currentState = GameState.Menu;
            this.Controls.Clear();
            this.Invalidate();

            int cx = this.ClientSize.Width / 2;
            int cy = this.ClientSize.Height / 2;

            lblTitle = new Label
            {
                Text = "🏁 TRAFFIC RACE SIMULATOR",
                ForeColor = Color.FromArgb(56, 189, 248),
                Font = new Font("Segoe UI", 32, FontStyle.Bold),
                AutoSize = false,
                TextAlign = ContentAlignment.MiddleCenter,
                Size = new Size(860, 80),
                Location = new Point(cx - 430, cy - 220),
                BackColor = Color.Transparent
            };
            this.Controls.Add(lblTitle);

            btnPlay = CreateStyledButton("БЫСТРЫЙ ЗАЕЗД", Color.FromArgb(16, 185, 129), cy - 95, (s, e) => StartGame());
            btnGarage = CreateStyledButton("ГАРАЖ И МАШИНЫ", Color.FromArgb(59, 130, 246), cy - 20, (s, e) => ShowGarage());
            Button btnExit = CreateStyledButton("ВЫХОД", Color.FromArgb(239, 68, 68), cy + 55, (s, e) => Application.Exit());

            this.Controls.Add(btnPlay);
            this.Controls.Add(btnGarage);
            this.Controls.Add(btnExit);

            lblCoins = new Label
            {
                Text = $"💰 Наличные: ${totalCoins}   |   🏆 Рекорд: {highScore}м   |   🚗 {carNames[selectedCarSkin]}",
                ForeColor = Color.FromArgb(250, 204, 21),
                Font = new Font("Segoe UI", 14, FontStyle.Bold),
                AutoSize = true,
                BackColor = Color.Transparent
            };
            lblCoins.Location = new Point(cx - lblCoins.PreferredWidth / 2, cy + 140);
            this.Controls.Add(lblCoins);
        }

        private Button CreateStyledButton(string text, Color color, int yPos, EventHandler onClick)
        {
            int cx = this.ClientSize.Width / 2;
            Button btn = new Button
            {
                Text = text,
                Font = new Font("Segoe UI", 14, FontStyle.Bold),
                BackColor = color,
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Size = new Size(340, 56),
                Location = new Point(cx - 170, yPos),
                Cursor = Cursors.Hand
            };
            btn.FlatAppearance.BorderSize = 0;

            using var btnPath = new GraphicsPath();
            btnPath.AddRoundedRectangle(new Rectangle(0, 0, btn.Width, btn.Height), 12);
            btn.Region = new Region(btnPath);

            Color hoverColor = ControlPaint.Light(color, 0.12f);
            btn.MouseEnter += (s, e) => btn.BackColor = hoverColor;
            btn.MouseLeave += (s, e) => btn.BackColor = color;
            btn.Click += onClick;
            return btn;
        }

        private void ShowGarage()
        {
            currentState = GameState.Garage;
            previewCarSkin = selectedCarSkin;
            this.Controls.Clear();
            this.Invalidate();

            int cx = this.ClientSize.Width / 2;
            int cy = this.ClientSize.Height / 2;

            Label lblGTitle = new Label
            {
                Text = "🏎️ АВТОСАЛОН СИМУЛЯТОРА",
                ForeColor = Color.FromArgb(56, 189, 248),
                Font = new Font("Segoe UI", 26, FontStyle.Bold),
                AutoSize = false,
                TextAlign = ContentAlignment.MiddleCenter,
                Size = new Size(640, 60),
                Location = new Point(cx - 320, cy - 230),
                BackColor = Color.Transparent
            };
            this.Controls.Add(lblGTitle);

            Panel cardPanel = new Panel
            {
                Size = new Size(220, 210),
                Location = new Point(cx - 110, cy - 150),
                BackColor = Color.FromArgb(30, 41, 59)
            };
            using var cardPath = new GraphicsPath();
            cardPath.AddRoundedRectangle(new Rectangle(0, 0, cardPanel.Width, cardPanel.Height), 18);
            cardPanel.Region = new Region(cardPath);
            this.Controls.Add(cardPanel);

            Button btnPrev = CreateStyledButton("◀", Color.FromArgb(71, 85, 105), cy - 75,
                (s, e) => { previewCarSkin = (previewCarSkin - 1 + 3) % 3; UpdateGarageUI(); });
            btnPrev.Size = new Size(70, 70);
            btnPrev.Location = new Point(cx - 210, cy - 75);

            Button btnNext = CreateStyledButton("▶", Color.FromArgb(71, 85, 105), cy - 75,
                (s, e) => { previewCarSkin = (previewCarSkin + 1) % 3; UpdateGarageUI(); });
            btnNext.Size = new Size(70, 70);
            btnNext.Location = new Point(cx + 140, cy - 75);

            this.Controls.Add(btnPrev);
            this.Controls.Add(btnNext);

            PictureBox pbPreview = new PictureBox
            {
                Width = 128,
                Height = 180,
                Location = new Point(46, 15),
                BackColor = Color.Transparent,
                SizeMode = PictureBoxSizeMode.Zoom,
                Name = "previewBox"
            };
            cardPanel.Controls.Add(pbPreview);

            lblGarageInfo = new Label
            {
                Font = new Font("Segoe UI", 15, FontStyle.Bold),
                ForeColor = Color.White,
                AutoSize = false,
                TextAlign = ContentAlignment.MiddleCenter,
                Size = new Size(640, 40),
                Location = new Point(cx - 320, cy + 75),
                BackColor = Color.Transparent
            };
            this.Controls.Add(lblGarageInfo);

            btnBuyOrSelect = CreateStyledButton("", Color.Green, cy + 125, BtnBuyOrSelect_Click);
            this.Controls.Add(btnBuyOrSelect);

            btnBack = CreateStyledButton("В МЕНЮ", Color.FromArgb(100, 116, 139), cy + 192, (s, e) => ShowMenu());
            this.Controls.Add(btnBack);

            UpdateGarageUI();
        }

        private void UpdateGarageUI()
        {
            Control[] found = this.Controls.Find("previewBox", true);
            if (found.Length > 0 && found[0] is PictureBox pb && playerSprites != null)
            {
                pb.Image = playerSprites[previewCarSkin];
            }

            if (lblGarageInfo != null && btnBuyOrSelect != null)
            {
                if (unlockedSkins[previewCarSkin])
                {
                    bool isSelected = previewCarSkin == selectedCarSkin;
                    lblGarageInfo.Text = isSelected
                        ? $"{carNames[previewCarSkin]} — ВЫБРАНО"
                        : $"{carNames[previewCarSkin]} (В наличии)";
                    btnBuyOrSelect.Text = isSelected ? "АКТИВНО" : "ВЫБРАТЬ МАШИНУ";
                    btnBuyOrSelect.BackColor = isSelected ? Color.FromArgb(37, 99, 235) : Color.FromArgb(16, 185, 129);
                }
                else
                {
                    lblGarageInfo.Text = $"{carNames[previewCarSkin]} — ${skinCosts[previewCarSkin]} (Баланс: ${totalCoins})";
                    btnBuyOrSelect.Text = "КУПИТЬ АВТО";
                    btnBuyOrSelect.BackColor = Color.FromArgb(245, 158, 11);
                }
            }
        }

        private void BtnBuyOrSelect_Click(object? sender, EventArgs e)
        {
            if (unlockedSkins[previewCarSkin])
            {
                selectedCarSkin = previewCarSkin;
                UpdateGarageUI();
            }
            else if (totalCoins >= skinCosts[previewCarSkin])
            {
                totalCoins -= skinCosts[previewCarSkin];
                unlockedSkins[previewCarSkin] = true;
                selectedCarSkin = previewCarSkin;
                MessageBox.Show("Покупка прошла успешно! Автомобиль выбран.", "Автосалон", MessageBoxButtons.OK, MessageBoxIcon.Information);
                UpdateGarageUI();
            }
            else
            {
                MessageBox.Show("Недостаточно наличных средств!", "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private void StartGame()
        {
            currentState = GameState.Playing;
            this.Controls.Clear();
            particles.Clear();
            score = 0;
            sessionCoins = 0;
            roadSpeed = 12;
            animTick = 0;
            goLeft = false;
            goRight = false;
            enemy2Active = false;

            int screenW = Math.Max(800, this.ClientSize.Width);
            int screenH = Math.Max(600, this.ClientSize.Height);
            int roadX = (screenW - 440) / 2;

            lblScore = new Label
            {
                ForeColor = Color.White,
                BackColor = Color.FromArgb(15, 23, 42),
                Font = new Font("Segoe UI", 16, FontStyle.Bold),
                AutoSize = true,
                Padding = new Padding(10, 6, 10, 6),
                Location = new Point(30, 26),
                Text = "Дистанция: 0м"
            };
            this.Controls.Add(lblScore);

            lblRunCoins = new Label
            {
                ForeColor = Color.FromArgb(250, 204, 21),
                BackColor = Color.FromArgb(15, 23, 42),
                Font = new Font("Segoe UI", 16, FontStyle.Bold),
                AutoSize = true,
                Padding = new Padding(10, 6, 10, 6),
                Location = new Point(30, 72),
                Text = "За заезд: $0"
            };
            this.Controls.Add(lblRunCoins);

            playerRect = new Rectangle(roadX + 188, screenH - 180, 64, 110);
            enemy1Rect = new Rectangle(roadX + 15, -300, 64, 110);
            enemy2Rect = new Rectangle(roadX + 125, -700, 64, 110);
            coinRect = new Rectangle(roadX + 29, -500, 34, 34);

            ResetEnemy(ref enemy1Rect, ref enemy1Skin, -300, Rectangle.Empty, false);
            ResetCoin();

            this.Invalidate();
            gameTimer?.Start();
        }

        private void MainGameTimerEvent(object? sender, EventArgs e)
        {
            animTick++;
            UpdateParticles();

            if (currentState != GameState.Playing)
            {
                this.Invalidate();
                return;
            }

            score += 2;
            if (lblScore != null) lblScore.Text = $"Дистанция: {score}м   |   Скорость: {roadSpeed * 8} км/ч";

            roadSpeed = Math.Min(24, 12 + (score / 250));

            int screenW = this.ClientSize.Width;
            int screenH = this.ClientSize.Height;
            int roadX = (screenW - 440) / 2;

            enemy1Rect.Y += Math.Max(6, roadSpeed - 2);

            if (score > 300 && !enemy2Active)
            {
                enemy2Active = true;
                ResetEnemy(ref enemy2Rect, ref enemy2Skin, -250, enemy1Rect, true);
            }
            if (enemy2Active)
            {
                enemy2Rect.Y += Math.Max(5, roadSpeed - 3);
            }

            coinRect.Y += roadSpeed;

            if (enemy1Rect.Y > screenH)
            {
                ResetEnemy(ref enemy1Rect, ref enemy1Skin, -rand.Next(300, 600), enemy2Rect, enemy2Active);
            }

            if (enemy2Active && enemy2Rect.Y > screenH)
            {
                ResetEnemy(ref enemy2Rect, ref enemy2Skin, -rand.Next(400, 800), enemy1Rect, true);
            }

            if (coinRect.Y > screenH)
            {
                ResetCoin();
            }

            if (goLeft && playerRect.X > roadX + 10)
            {
                playerRect.X -= carSpeed;
            }
            if (goRight && playerRect.Right < roadX + 430)
            {
                playerRect.X += carSpeed;
            }

            Rectangle playerHitbox = playerRect;
            playerHitbox.Inflate(-6, -8);

            if (playerHitbox.IntersectsWith(coinRect))
            {
                totalCoins += 25;
                sessionCoins += 25;
                if (lblRunCoins != null) lblRunCoins.Text = $"За заезд: ${sessionCoins}";
                SpawnParticles(coinRect.X + coinRect.Width / 2f, coinRect.Y + coinRect.Height / 2f, Color.FromArgb(250, 204, 21), 14);
                ResetCoin();
            }

            Rectangle e1Box = enemy1Rect;
            e1Box.Inflate(-6, -8);
            bool crash1 = playerHitbox.IntersectsWith(e1Box);

            bool crash2 = false;
            if (enemy2Active)
            {
                Rectangle e2Box = enemy2Rect;
                e2Box.Inflate(-6, -8);
                crash2 = playerHitbox.IntersectsWith(e2Box);
            }

            if (crash1 || crash2)
            {
                SpawnParticles(playerRect.X + playerRect.Width / 2f, playerRect.Y + playerRect.Height / 2f, Color.FromArgb(248, 113, 113), 28);
                SpawnParticles(playerRect.X + playerRect.Width / 2f, playerRect.Y + playerRect.Height / 2f, Color.FromArgb(251, 191, 36), 18);
                GameOver();
            }

            this.Invalidate();
        }

        private void ResetEnemy(ref Rectangle enemy, ref int skin, int startY, Rectangle otherEnemy, bool hasOther)
        {
            int screenW = this.ClientSize.Width;
            int roadX = (screenW - 440) / 2;
            int[] lanes = { roadX + 15, roadX + 125, roadX + 235, roadX + 345 };

            int chosenLane = lanes[rand.Next(lanes.Length)];
            int chosenY = startY;

            if (hasOther && Math.Abs(otherEnemy.X - chosenLane) < 50 && Math.Abs(otherEnemy.Y - chosenY) < 220)
            {
                chosenY -= 260;
            }

            enemy.X = chosenLane;
            enemy.Y = chosenY;
            skin = rand.Next(3);
        }

        private void ResetCoin()
        {
            int screenW = this.ClientSize.Width;
            int roadX = (screenW - 440) / 2;
            int[] lanes = { roadX + 29, roadX + 139, roadX + 249, roadX + 359 };

            coinRect.X = lanes[rand.Next(lanes.Length)];
            coinRect.Y = -rand.Next(500, 1000);
        }

        private void GameOver()
        {
            currentState = GameState.GameOver;

            if (score > highScore)
            {
                highScore = score;
            }

            const int finishBonus = 100;
            totalCoins += finishBonus;
            sessionCoins += finishBonus;

            int cx = this.ClientSize.Width / 2;
            int cy = this.ClientSize.Height / 2;

            gameOverPanel = new Panel
            {
                Size = new Size(460, 320),
                Location = new Point(cx - 230, cy - 160),
                BackColor = Color.FromArgb(30, 41, 59)
            };

            using var panelPath = new GraphicsPath();
            panelPath.AddRoundedRectangle(new Rectangle(0, 0, gameOverPanel.Width, gameOverPanel.Height), 20);
            gameOverPanel.Region = new Region(panelPath);

            Label lblOverTitle = new Label
            {
                Text = "💥 АВАРИЯ НА ТРАССЕ",
                ForeColor = Color.FromArgb(248, 113, 113),
                Font = new Font("Segoe UI", 20, FontStyle.Bold),
                AutoSize = false,
                TextAlign = ContentAlignment.MiddleCenter,
                Size = new Size(420, 50),
                Location = new Point(20, 20),
                BackColor = Color.Transparent
            };
            gameOverPanel.Controls.Add(lblOverTitle);

            Label lblStats = new Label
            {
                Text = $"Пройденная дистанция: {score} м\nЗаработано за заезд: +${sessionCoins}\nВаш рекорд: {highScore} м",
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 14, FontStyle.Regular),
                AutoSize = false,
                TextAlign = ContentAlignment.MiddleCenter,
                Size = new Size(400, 90),
                Location = new Point(30, 85),
                BackColor = Color.Transparent
            };
            gameOverPanel.Controls.Add(lblStats);

            Button btnRestart = new Button
            {
                Text = "ИГРАТЬ СНОВА",
                Font = new Font("Segoe UI", 14, FontStyle.Bold),
                BackColor = Color.FromArgb(16, 185, 129),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Size = new Size(200, 50),
                Location = new Point(30, 220),
                Cursor = Cursors.Hand
            };
            btnRestart.FlatAppearance.BorderSize = 0;
            btnRestart.Click += (s, e) => StartGame();
            gameOverPanel.Controls.Add(btnRestart);

            Button btnMenu = new Button
            {
                Text = "В МЕНЮ",
                Font = new Font("Segoe UI", 14, FontStyle.Bold),
                BackColor = Color.FromArgb(71, 85, 105),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Size = new Size(200, 50),
                Location = new Point(240, 220),
                Cursor = Cursors.Hand
            };
            btnMenu.FlatAppearance.BorderSize = 0;
            btnMenu.Click += (s, e) => ShowMenu();
            gameOverPanel.Controls.Add(btnMenu);

            this.Controls.Add(gameOverPanel);
            gameOverPanel.BringToFront();
        }

        private void Form1_KeyDown(object? sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Escape) Application.Exit();
            if (e.KeyCode == Keys.Left || e.KeyCode == Keys.A) goLeft = true;
            if (e.KeyCode == Keys.Right || e.KeyCode == Keys.D) goRight = true;
            if (currentState == GameState.GameOver && (e.KeyCode == Keys.R || e.KeyCode == Keys.Enter))
            {
                StartGame();
            }
        }

        private void Form1_KeyUp(object? sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Left || e.KeyCode == Keys.A) goLeft = false;
            if (e.KeyCode == Keys.Right || e.KeyCode == Keys.D) goRight = false;
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                gameTimer?.Stop();
                gameTimer?.Dispose();
                if (playerSprites != null)
                {
                    foreach (var bmp in playerSprites) bmp.Dispose();
                }
                if (enemySprites != null)
                {
                    foreach (var bmp in enemySprites) bmp.Dispose();
                }
                coinSprite?.Dispose();
            }
            base.Dispose(disposing);
        }
    }

    public static class GraphicsExtensions
    {
        public static void AddRoundedRectangle(this GraphicsPath path, Rectangle rect, int radius)
        {
            int d = Math.Max(2, radius * 2);
            path.AddArc(rect.X, rect.Y, d, d, 180, 90);
            path.AddArc(rect.Right - d, rect.Y, d, d, 270, 90);
            path.AddArc(rect.Right - d, rect.Bottom - d, d, d, 0, 90);
            path.AddArc(rect.X, rect.Bottom - d, d, d, 90, 90);
            path.CloseFigure();
        }
    }
}
