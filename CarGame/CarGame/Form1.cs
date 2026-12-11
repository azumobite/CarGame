using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace CarGame
{
    public partial class Form1 : Form
    {
        private enum GameState { Menu, Garage, Playing, GameOver }
        private GameState currentState = GameState.Menu;

        private System.Windows.Forms.Timer? gameTimer;
        private int score = 0;
        private int highScore = 0;
        private int totalCoins = 600;
        private int roadSpeed = 12;
        private int carSpeed = 13;
        private bool goLeft, goRight;

        private int selectedCarSkin = 0;
        private bool[] unlockedSkins = { true, false, false };
        private int[] skinCosts = { 0, 500, 1000 };

        private PictureBox? playerCar;
        private PictureBox? enemyCar1; // Первый автомобиль трафика
        private PictureBox? enemyCar2; // Второй автомобиль трафика (появляется при разгоне)
        private PictureBox? coin;
        private Label? lblScore;
        private Label? lblCoins;
        private Label? lblTitle;
        private Button? btnPlay;
        private Button? btnGarage;
        private Button? btnBack;
        private Button? btnBuyOrSelect;
        private Label? lblGarageInfo;

        // Элементы красивого кастомного окна проигрыша
        private Panel? gameOverPanel;

        private Random rand = new Random();

        public Form1()
        {
            SetupWindow();
            ShowMenu();
        }

        private void SetupWindow()
        {
            this.WindowState = FormWindowState.Maximized;
            this.FormBorderStyle = FormBorderStyle.None;
            this.BackColor = Color.FromArgb(15, 23, 42);
            this.DoubleBuffered = true;

            this.KeyDown += Form1_KeyDown;
            this.KeyUp += Form1_KeyUp;
            this.Paint += Form1_Paint;

            gameTimer = new System.Windows.Forms.Timer();
            gameTimer.Interval = 20;
            gameTimer.Tick += MainGameTimerEvent;
        }

        private void Form1_Paint(object? sender, PaintEventArgs e)
        {
            if (currentState == GameState.Menu || currentState == GameState.Garage)
            {
                using (LinearGradientBrush bgBrush = new LinearGradientBrush(
                    this.ClientRectangle, Color.FromArgb(15, 23, 42), Color.FromArgb(30, 41, 59), 45f))
                {
                    e.Graphics.FillRectangle(bgBrush, this.ClientRectangle);
                }
                return;
            }

            if (currentState != GameState.Playing) return;

            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            int screenW = this.ClientSize.Width;
            int screenH = this.ClientSize.Height;
            int roadW = 440;
            int roadX = (screenW - roadW) / 2;

            using (Brush grassBrush = new SolidBrush(Color.FromArgb(15, 118, 110)))
            {
                g.FillRectangle(grassBrush, 0, 0, roadX, screenH);
                g.FillRectangle(grassBrush, roadX + roadW, 0, screenW - (roadX + roadW), screenH);
            }

            using (LinearGradientBrush roadBrush = new LinearGradientBrush(
                new Point(roadX, 0), new Point(roadX + roadW, 0),
                Color.FromArgb(51, 65, 85), Color.FromArgb(30, 41, 59)))
            {
                g.FillRectangle(roadBrush, roadX, 0, roadW, screenH);
            }

            int borderOffset = (score * roadSpeed) % 40;
            for (int y = -40 + borderOffset; y < screenH; y += 40)
            {
                using (Brush redBrush = new SolidBrush(Color.FromArgb(225, 29, 72)))
                {
                    g.FillRectangle(redBrush, roadX - 8, y, 8, 20);
                    g.FillRectangle(redBrush, roadX + roadW, y, 8, 20);
                }
            }

            int lineOffset = (score * roadSpeed) % 60;
            using (Pen linePen = new Pen(Color.FromArgb(241, 245, 249), 4))
            {
                linePen.DashStyle = DashStyle.Dash;
                g.DrawLine(linePen, roadX + 110, -60 + lineOffset, roadX + 110, screenH);
                g.DrawLine(linePen, roadX + 220, -60 + lineOffset, roadX + 220, screenH);
                g.DrawLine(linePen, roadX + 330, -60 + lineOffset, roadX + 330, screenH);
            }

            int decorOffset = (score * roadSpeed) % 150;
            for (int y = -150 + decorOffset; y < screenH + 150; y += 150)
            {
                DrawRoadSidePost(g, roadX - 35, y);
                DrawRoadSidePost(g, roadX + roadW + 15, y);
            }
        }

        private void DrawRoadSidePost(Graphics g, int x, int y)
        {
            g.FillRectangle(Brushes.Gray, x, y, 6, 40);
            g.FillEllipse(Brushes.Yellow, x - 4, y, 14, 14);
        }

        private Bitmap CreateCarImage(int skinId, bool isPlayer)
        {
            Bitmap bmp = new Bitmap(64, 110);
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;

                if (skinId == 0)
                {
                    Color mainColor = isPlayer ? Color.FromArgb(37, 99, 235) : Color.FromArgb(220, 38, 38);
                    using (GraphicsPath body = new GraphicsPath())
                    {
                        body.AddPolygon(new Point[] { new Point(12, 10), new Point(52, 10), new Point(58, 25), new Point(58, 90), new Point(6, 90), new Point(6, 25) });
                        g.FillPath(new LinearGradientBrush(new Point(0, 0), new Point(64, 0), mainColor, ControlPaint.Dark(mainColor)), body);
                        g.DrawPath(Pens.Black, body);
                    }
                    g.FillRectangle(new SolidBrush(Color.FromArgb(15, 23, 42)), 14, 28, 36, 20);
                    g.FillRectangle(new SolidBrush(Color.FromArgb(15, 23, 42)), 14, 70, 36, 14);
                    g.FillRectangle(new SolidBrush(mainColor), 14, 48, 36, 22);
                }
                else if (skinId == 1)
                {
                    Color mainColor = isPlayer ? Color.FromArgb(16, 185, 129) : Color.FromArgb(168, 85, 247);
                    g.FillRectangle(new SolidBrush(Color.FromArgb(15, 23, 42)), 6, 96, 52, 6);
                    using (GraphicsPath body = new GraphicsPath())
                    {
                        body.AddPolygon(new Point[] { new Point(16, 8), new Point(48, 8), new Point(58, 22), new Point(60, 95), new Point(4, 95), new Point(6, 22) });
                        g.FillPath(new LinearGradientBrush(new Point(0, 0), new Point(64, 0), mainColor, ControlPaint.Dark(mainColor)), body);
                        g.DrawPath(Pens.Black, body);
                    }
                    g.FillRectangle(new SolidBrush(Color.FromArgb(15, 23, 42)), 12, 26, 40, 22);
                    g.FillRectangle(new SolidBrush(Color.FromArgb(15, 23, 42)), 14, 68, 36, 14);
                    g.FillRectangle(new SolidBrush(mainColor), 14, 48, 36, 20);
                }
                else
                {
                    Color mainColor = isPlayer ? Color.FromArgb(245, 158, 11) : Color.FromArgb(75, 85, 99);
                    using (GraphicsPath body = new GraphicsPath())
                    {
                        body.AddRectangle(new Rectangle(4, 8, 56, 94));
                        g.FillPath(new LinearGradientBrush(new Point(0, 0), new Point(64, 0), mainColor, ControlPaint.Dark(mainColor)), body);
                        g.DrawPath(Pens.Black, body);
                    }
                    g.FillRectangle(new SolidBrush(Color.FromArgb(15, 23, 42)), 8, 18, 48, 28);
                    g.FillRectangle(new SolidBrush(Color.FromArgb(15, 23, 42)), 8, 70, 48, 20);
                    g.FillRectangle(new SolidBrush(mainColor), 8, 46, 48, 24);
                }

                g.FillRectangle(Brushes.Black, -2, 18, 8, 24);
                g.FillRectangle(Brushes.Black, 58, 18, 8, 24);
                g.FillRectangle(Brushes.Black, -2, 68, 8, 24);
                g.FillRectangle(Brushes.Black, 58, 68, 8, 24);

                if (isPlayer)
                {
                    g.FillEllipse(Brushes.Cyan, 10, 2, 10, 6);
                    g.FillEllipse(Brushes.Cyan, 44, 2, 10, 6);
                }
                else
                {
                    g.FillEllipse(Brushes.Red, 10, 102, 10, 6);
                    g.FillEllipse(Brushes.Red, 44, 102, 10, 6);
                }
            }
            return bmp;
        }

        private Bitmap CreateCoinImage()
        {
            Bitmap bmp = new Bitmap(32, 32);
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.FillEllipse(Brushes.Gold, 2, 2, 28, 28);
                g.DrawEllipse(Pens.DarkGoldenrod, 2, 2, 28, 28);
                using (Font font = new Font("Arial", 15, FontStyle.Bold))
                {
                    g.DrawString("$", font, Brushes.DarkGoldenrod, 6, 2);
                }
            }
            return bmp;
        }

        private void ShowMenu()
        {
            currentState = GameState.Menu;
            this.Controls.Clear();
            this.Invalidate();

            int cx = this.ClientSize.Width / 2;
            int cy = this.ClientSize.Height / 2;

            lblTitle = new Label
            {
                Text = "🏁 TRAFFIC RACE SIMULATOR",
                ForeColor = Color.FromArgb(56, 189, 248),
                Font = new Font("Segoe UI", 30, FontStyle.Bold),
                AutoSize = false,
                TextAlign = ContentAlignment.MiddleCenter,
                Size = new Size(800, 80),
                Location = new Point(cx - 400, cy - 200),
                BackColor = Color.Transparent
            };
            this.Controls.Add(lblTitle);

            btnPlay = CreateStyledButton("БЫСТРЫЙ ЗАЕЗД", Color.FromArgb(16, 185, 129), cy - 80, (s, e) => StartGame());
            btnGarage = CreateStyledButton("ГАРАЖ И МАШИНЫ", Color.FromArgb(59, 130, 246), cy - 10, (s, e) => ShowGarage());
            Button btnExit = CreateStyledButton("ВЫХОД", Color.FromArgb(239, 68, 68), cy + 60, (s, e) => Application.Exit());

            this.Controls.Add(btnPlay);
            this.Controls.Add(btnGarage);
            this.Controls.Add(btnExit);

            lblCoins = new Label
            {
                Text = $"💰 Наличные: ${totalCoins}   |   🏆 Рекорд: {highScore}м",
                ForeColor = Color.FromArgb(250, 204, 21),
                Font = new Font("Segoe UI", 16, FontStyle.Bold),
                AutoSize = true,
                BackColor = Color.Transparent
            };
            lblCoins.Location = new Point(cx - lblCoins.Width / 2, cy + 150);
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
                Size = new Size(320, 55),
                Location = new Point(cx - 160, yPos),
                Cursor = Cursors.Hand
            };
            btn.FlatAppearance.BorderSize = 0;
            btn.Click += onClick;
            return btn;
        }

        private void ShowGarage()
        {
            currentState = GameState.Garage;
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
                Size = new Size(600, 60),
                Location = new Point(cx - 300, cy - 220),
                BackColor = Color.Transparent
            };
            this.Controls.Add(lblGTitle);

            Button btnPrev = CreateStyledButton("◀", Color.FromArgb(71, 85, 105), cy - 90, (s, e) => { selectedCarSkin = (selectedCarSkin - 1 + 3) % 3; UpdateGarageUI(); });
            btnPrev.Size = new Size(70, 70);
            btnPrev.Location = new Point(cx - 220, cy - 90);

            Button btnNext = CreateStyledButton("▶", Color.FromArgb(71, 85, 105), cy - 90, (s, e) => { selectedCarSkin = (selectedCarSkin + 1) % 3; UpdateGarageUI(); });
            btnNext.Size = new Size(70, 70);
            btnNext.Location = new Point(cx + 150, cy - 90);

            this.Controls.Add(btnPrev);
            this.Controls.Add(btnNext);

            PictureBox pbPreview = new PictureBox
            {
                Width = 120,
                Height = 180,
                Location = new Point(cx - 60, cy - 120),
                BackColor = Color.Transparent,
                SizeMode = PictureBoxSizeMode.Zoom
            };
            pbPreview.Name = "previewBox";
            this.Controls.Add(pbPreview);

            lblGarageInfo = new Label
            {
                Font = new Font("Segoe UI", 16, FontStyle.Bold),
                ForeColor = Color.White,
                AutoSize = false,
                TextAlign = ContentAlignment.MiddleCenter,
                Size = new Size(500, 40),
                Location = new Point(cx - 250, cy + 80),
                BackColor = Color.Transparent
            };
            this.Controls.Add(lblGarageInfo);

            btnBuyOrSelect = CreateStyledButton("", Color.Green, cy + 130, BtnBuyOrSelect_Click);
            this.Controls.Add(btnBuyOrSelect);

            btnBack = CreateStyledButton("В МЕНЮ", Color.FromArgb(100, 116, 139), cy + 195, (s, e) => ShowMenu());
            this.Controls.Add(btnBack);

            UpdateGarageUI();
        }

        private void UpdateGarageUI()
        {
            Control[] found = this.Controls.Find("previewBox", true);
            if (found.Length > 0 && found[0] is PictureBox pb)
            {
                pb.Image = CreateCarImage(selectedCarSkin, true);
            }

            if (lblGarageInfo != null && btnBuyOrSelect != null)
            {
                string[] carNames = { "1. Бизнес Седан (Sport)", "2. Трековый Суперкар (GT)", "3. Тяжелый Пикап (4x4)" };

                if (unlockedSkins[selectedCarSkin])
                {
                    lblGarageInfo.Text = $"{carNames[selectedCarSkin]} (В наличии)";
                    btnBuyOrSelect.Text = "ВЫБРАТЬ МАШИНУ";
                    btnBuyOrSelect.BackColor = Color.FromArgb(16, 185, 129);
                }
                else
                {
                    lblGarageInfo.Text = $"{carNames[selectedCarSkin]} — ${skinCosts[selectedCarSkin]}";
                    btnBuyOrSelect.Text = "КУПИТЬ АВТО";
                    btnBuyOrSelect.BackColor = Color.FromArgb(245, 158, 11);
                }
            }
        }

        private void BtnBuyOrSelect_Click(object? sender, EventArgs e)
        {
            if (unlockedSkins[selectedCarSkin])
            {
                MessageBox.Show("Автомобиль выбран для гонки!", "Гараж", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            else
            {
                if (totalCoins >= skinCosts[selectedCarSkin])
                {
                    totalCoins -= skinCosts[selectedCarSkin];
                    unlockedSkins[selectedCarSkin] = true;
                    MessageBox.Show("Покупка прошла успешно!", "Автосалон", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    UpdateGarageUI();
                }
                else
                {
                    MessageBox.Show("Недостаточно наличных средств!", "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
            }
        }

        private void StartGame()
        {
            currentState = GameState.Playing;
            this.Controls.Clear();
            score = 0;
            roadSpeed = 12;

            int screenW = this.ClientSize.Width;
            int roadX = (screenW - 440) / 2;

            lblScore = new Label
            {
                ForeColor = Color.White,
                BackColor = Color.Transparent,
                Font = new Font("Segoe UI", 18, FontStyle.Bold),
                AutoSize = true,
                Location = new Point(40, 30),
                Text = "Дистанция: 0м"
            };
            this.Controls.Add(lblScore);

            playerCar = new PictureBox
            {
                Width = 64,
                Height = 110,
                BackColor = Color.Transparent,
                Image = CreateCarImage(selectedCarSkin, true),
                Location = new Point(roadX + 188, this.ClientSize.Height - 180)
            };
            this.Controls.Add(playerCar);

            // Первая машина трафика (всегда на дороге)
            enemyCar1 = new PictureBox { Width = 64, Height = 110, BackColor = Color.Transparent };
            ResetEnemy(enemyCar1, -300);
            this.Controls.Add(enemyCar1);

            // Вторая машина трафика (активируется при наборе очков > 300)
            enemyCar2 = new PictureBox { Width = 64, Height = 110, BackColor = Color.Transparent, Visible = false };
            ResetEnemy(enemyCar2, -700);
            this.Controls.Add(enemyCar2);

            coin = new PictureBox
            {
                Width = 32,
                Height = 32,
                BackColor = Color.Transparent,
                Image = CreateCoinImage()
            };
            ResetCoin();
            this.Controls.Add(coin);

            gameTimer?.Start();
        }

        private void MainGameTimerEvent(object? sender, EventArgs e)
        {
            if (currentState != GameState.Playing) return;

            score += 2;
            if (lblScore != null) lblScore.Text = "Дистанция: " + score + "м";
            this.Invalidate();

            // Плавное увеличение скорости игры в зависимости от дистанции
            roadSpeed = 12 + (score / 250);
            if (roadSpeed > 24) roadSpeed = 24; // Ограничение максимальной скорости

            int screenW = this.ClientSize.Width;
            int roadX = (screenW - 440) / 2;

            // Движение трафика
            if (enemyCar1 != null) enemyCar1.Top += roadSpeed - 2;

            // Вторая машина появляется в плотном потоке, когда счет переваливает за 300м
            if (enemyCar2 != null)
            {
                if (score > 300) enemyCar2.Visible = true;
                if (enemyCar2.Visible) enemyCar2.Top += roadSpeed - 3;
            }

            if (coin != null) coin.Top += roadSpeed;

            // Перенос машин за верхний край экрана при выезде вниз
            if (enemyCar1 != null && enemyCar1.Top > this.ClientSize.Height)
            {
                ResetEnemy(enemyCar1, -rand.Next(300, 600));
            }

            if (enemyCar2 != null && enemyCar2.Visible && enemyCar2.Top > this.ClientSize.Height)
            {
                ResetEnemy(enemyCar2, -rand.Next(400, 800));
            }

            if (coin != null && coin.Top > this.ClientSize.Height)
            {
                ResetCoin();
            }

            if (playerCar != null)
            {
                if (goLeft && playerCar.Left > roadX + 10)
                {
                    playerCar.Left -= carSpeed;
                }
                if (goRight && playerCar.Left + playerCar.Width < roadX + 430)
                {
                    playerCar.Left += carSpeed;
                }

                if (coin != null && playerCar.Bounds.IntersectsWith(coin.Bounds))
                {
                    totalCoins += 25;
                    ResetCoin();
                }

                // Проверка столкновений с любой из машин потока
                bool crash1 = enemyCar1 != null && playerCar.Bounds.IntersectsWith(enemyCar1.Bounds);
                bool crash2 = enemyCar2 != null && enemyCar2.Visible && playerCar.Bounds.IntersectsWith(enemyCar2.Bounds);

                if (crash1 || crash2)
                {
                    GameOver();
                }
            }
        }

        private void ResetEnemy(PictureBox enemy, int startY)
        {
            int screenW = this.ClientSize.Width;
            int roadX = (screenW - 440) / 2;
            int[] lanes = { roadX + 15, roadX + 125, roadX + 235, roadX + 345 };

            enemy.Left = lanes[rand.Next(lanes.Length)];
            enemy.Top = startY;
            enemy.Image = CreateCarImage(rand.Next(3), false);
        }

        private void ResetCoin()
        {
            if (coin == null) return;
            int screenW = this.ClientSize.Width;
            int roadX = (screenW - 440) / 2;
            int[] lanes = { roadX + 30, roadX + 140, roadX + 250, roadX + 360 };

            coin.Left = lanes[rand.Next(lanes.Length)];
            coin.Top = -rand.Next(500, 1000);
        }

        // --- КРАСИВОЕ КАТЕГОРИЧЕСКОЕ ОКНО АВАРИИ ---
        private void GameOver()
        {
            gameTimer?.Stop();
            currentState = GameState.GameOver;

            if (score > highScore)
            {
                highScore = score;
            }
            totalCoins += 100; // Награда за заезд

            int cx = this.ClientSize.Width / 2;
            int cy = this.ClientSize.Height / 2;

            // Затемняющаяся стильная панель поверх экрана
            gameOverPanel = new Panel
            {
                Size = new Size(460, 320),
                Location = new Point(cx - 230, cy - 160),
                BackColor = Color.FromArgb(30, 41, 59)
            };

            // Красивая рамка панели
            Label lblOverTitle = new Label
            {
                Text = "💥 АВАРИЯ НА ТРАССЕ",
                ForeColor = Color.FromArgb(239, 68, 68),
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
                Text = $"Пройденная дистанция: {score} м\nЗаработано наличных: +$100\nВаш рекорд: {highScore} м",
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
                Location = new Point(40, 210),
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
                Location = new Point(250, 210),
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
        }

        private void Form1_KeyUp(object? sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Left || e.KeyCode == Keys.A) goLeft = false;
            if (e.KeyCode == Keys.Right || e.KeyCode == Keys.D) goRight = false;
        }
    }

    public static class GraphicsExtensions
    {
        public static void AddRoundedRectangle(this GraphicsPath path, Rectangle rect, int radius)
        {
            int d = radius * 2;
            path.AddArc(rect.X, rect.Y, d, d, 180, 90);
            path.AddArc(rect.Right - d, rect.Y, d, d, 270, 90);
            path.AddArc(rect.Right - d, rect.Bottom - d, d, d, 0, 90);
            path.AddArc(rect.X, rect.Bottom - d, d, d, 90, 90);
            path.CloseFigure();
        }
    }
}