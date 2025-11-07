using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Reflection.Emit;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using static System.Windows.Forms.VisualStyles.VisualStyleElement;

namespace Zombie_shooter
{
    public partial class frmZombieShooter : Form
    {
        bool goup;
        bool godown;
        bool goleft;
        bool goright;
        string facing = "up";
        double playerHealth = 100;
        int speed = 10;
        int ammo = 10;
        int zombieSpeed = 3;
        int bossHealth = 0;
        bool bossActive = false;
        int score = 0;
        bool gameOver = false;
        bool healthOnMap = false;
        Random rnd = new Random();

        int waveNumber = 1;
        int zombiesPerWave = 1;

        // prevents starting next wave multiple times at once
        bool startingNextWave = false;

        public frmZombieShooter()
        {
            InitializeComponent();
            StartWave();
        }

        private void keyisdown(object sender, KeyEventArgs e)
        {
            if (gameOver) return;

            if (e.KeyCode == Keys.Left || e.KeyCode == Keys.A)
            {
                goleft = true;
                facing = "left";
                picPlayer.Image = Properties.Resources.left;
            }
            if (e.KeyCode == Keys.Right || e.KeyCode == Keys.D)
            {
                goright = true;
                facing = "right";
                picPlayer.Image = Properties.Resources.right;
            }
            if (e.KeyCode == Keys.Up || e.KeyCode == Keys.W)
            {
                goup = true;
                facing = "up";
                picPlayer.Image = Properties.Resources.up;
            }
            if (e.KeyCode == Keys.Down || e.KeyCode == Keys.S)
            {
                godown = true;
                facing = "down";
                picPlayer.Image = Properties.Resources.down;
            }
        }

        private void keyisup(object sender, KeyEventArgs e)
        {
            if (gameOver) return;

            if (e.KeyCode == Keys.Left || e.KeyCode == Keys.A) goleft = false;
            if (e.KeyCode == Keys.Right || e.KeyCode == Keys.D) goright = false;
            if (e.KeyCode == Keys.Up || e.KeyCode == Keys.W) goup = false;
            if (e.KeyCode == Keys.Down || e.KeyCode == Keys.S) godown = false;

            if (e.KeyCode == Keys.Space && ammo > 0)
            {
                ammo--;
                shoot(facing);
                if (ammo <= 1) DropAmmo();
            }
        }

        private void gameEngine(object sender, EventArgs e)
        {
            // health / game over
            if (playerHealth > 1)
            {
                int healthInt = Math.Max(0, Math.Min(100, Convert.ToInt32(playerHealth)));
                pgbHealth.Value = healthInt;
            }
            else
            {
                picPlayer.Image = Properties.Resources.dead;
                timer1.Stop();
                gameOver = true;
            }

            lblAmmo.Text = "   Ammo:  " + ammo;
            lblKills.Text = "Kills: " + score;
            lblRound.Text = "Round: " + waveNumber;

            if (playerHealth < 20 && !healthOnMap)
            {
                DropHealth();
                healthOnMap = true;
            }

            if (playerHealth < 20)
            {
                try { pgbHealth.ForeColor = System.Drawing.Color.Red; } catch { }
            }

            // player movement
            if (goleft && picPlayer.Left > 0) picPlayer.Left -= speed;
            if (goright && picPlayer.Left + picPlayer.Width < 930) picPlayer.Left += speed;
            if (goup && picPlayer.Top > 60) picPlayer.Top -= speed;
            if (godown && picPlayer.Top + picPlayer.Height < 700) picPlayer.Top += speed;

            // iterate backwards so removal is safe
            for (int i = this.Controls.Count - 1; i >= 0; i--)
            {
                Control x = this.Controls[i];

                // ammo pickup
                if (x is PictureBox && x.Tag != null && x.Tag.ToString() == "ammo")
                {
                    if (x.Bounds.IntersectsWith(picPlayer.Bounds))
                    {
                        this.Controls.Remove(x);
                        x.Dispose();
                        ammo += 5;
                    }
                }

                // health pickup
                if (x is PictureBox && x.Tag != null && x.Tag.ToString() == "health")
                {
                    if (x.Bounds.IntersectsWith(picPlayer.Bounds))
                    {
                        this.Controls.Remove(x);
                        x.Dispose();
                        playerHealth += 100;
                        if (playerHealth > 100) playerHealth = 100;
                        healthOnMap = false;
                    }
                }

                // bullet out-of-bounds
                if (x is PictureBox && x.Tag != null && x.Tag.ToString() == "bullet")
                {
                    if (x.Left < 1 || x.Left > 930 || x.Top < 10 || x.Top > 700)
                    {
                        this.Controls.Remove(x);
                        x.Dispose();
                    }
                }

                // zombie logic
                if (x is PictureBox && x.Tag != null && x.Tag.ToString() == "zombie")
                {
                    PictureBox zombiePb = (PictureBox)x;

                    // damage player on contact
                    if (zombiePb.Bounds.IntersectsWith(picPlayer.Bounds))
                    {
                        playerHealth -= 1;
                    }

                    // move towards player
                    if (zombiePb.Left > picPlayer.Left)
                    {
                        zombiePb.Left -= zombieSpeed;
                        zombiePb.Image = Properties.Resources.zleft;
                    }
                    if (zombiePb.Top > picPlayer.Top)
                    {
                        zombiePb.Top -= zombieSpeed;
                        zombiePb.Image = Properties.Resources.zup;
                    }
                    if (zombiePb.Left < picPlayer.Left)
                    {
                        zombiePb.Left += zombieSpeed;
                        zombiePb.Image = Properties.Resources.zright;
                    }
                    if (zombiePb.Top < picPlayer.Top)
                    {
                        zombiePb.Top += zombieSpeed;
                        zombiePb.Image = Properties.Resources.zdown;
                    }
                    // check bullets colliding with this zombie
                    for (int j = this.Controls.Count - 1; j >= 0; j--)
                    {
                        Control c = this.Controls[j];
                        if (c is PictureBox && c.Tag != null && c.Tag.ToString() == "bullet")
                        {
                            if (zombiePb.Bounds.IntersectsWith(c.Bounds))
                            {
                                // update score
                                score++;

                                // remove bullet
                                this.Controls.Remove(c);
                                c.Dispose();

                                // remove zombie
                                if (this.Controls.Contains(zombiePb))
                                {
                                    this.Controls.Remove(zombiePb);
                                    zombiePb.Dispose();
                                }

                                // After removing, check actual zombie count on form
                                int remaining = GetZombieCount();
                                if (remaining == 0 && !gameOver && !startingNextWave)
                                {
                                    startingNextWave = true; // prevent double-start
                                    // small delay before starting next wave
                                    Task.Delay(2000).ContinueWith(_ =>
                                    {
                                        this.Invoke((Action)(() =>
                                        {
                                            NextWave();
                                            startingNextWave = false;
                                        }));
                                    });
                                }

                                // break out of the bullet loop because this zombie is removed
                                break;
                            }
                        }
                    }
                }

                if (x is PictureBox && x.Tag != null && x.Tag.ToString() == "boss")
                {
                    PictureBox bossPb = (PictureBox)x;

                    int bossSpeed = 2;
                    if (bossPb.Left > picPlayer.Left) bossPb.Left -= bossSpeed;
                    if (bossPb.Left < picPlayer.Left) bossPb.Left += bossSpeed;
                    if (bossPb.Top > picPlayer.Top) bossPb.Top -= bossSpeed;
                    if (bossPb.Top < picPlayer.Top) bossPb.Top += bossSpeed;

                    if (bossPb.Bounds.IntersectsWith(picPlayer.Bounds))
                    {
                        playerHealth -= 2; // boss hits harder
                    }

                    // bullet hit detection
                    for (int j = this.Controls.Count - 1; j >= 0; j--)
                    {
                        Control c = this.Controls[j];
                        if (c is PictureBox && c.Tag != null && c.Tag.ToString() == "bullet")
                        {
                            if (bossPb.Bounds.IntersectsWith(c.Bounds))
                            {
                                this.Controls.Remove(c);
                                c.Dispose();

                                bossHealth--;
                                Console.WriteLine("Boss hit! Remaining health: " + bossHealth);

                                if (bossHealth <= 0)
                                {
                                    score += 10;
                                    this.Controls.Remove(bossPb);
                                    bossPb.Dispose();
                                    bossActive = false;

                                    if (!gameOver && !startingNextWave)
                                    {
                                        startingNextWave = true;
                                        Task.Delay(3000).ContinueWith(_ =>
                                        {
                                            this.Invoke((Action)(() =>
                                            {
                                                NextWave();
                                                startingNextWave = false;
                                            }));
                                        });
                                    }
                                }
                                break;
                            }
                        }
                    }
                }
            }
        }

        // returns the number of active zombie pictureboxes on the form
        private int GetZombieCount()
        {
            return this.Controls.OfType<PictureBox>().Count(pb => pb.Tag != null && pb.Tag.ToString() == "zombie");
        }

        private void DropAmmo()
        {
            PictureBox ammoPic = new PictureBox();
            ammoPic.Image = Properties.Resources.ammo_Image;
            ammoPic.SizeMode = PictureBoxSizeMode.AutoSize;
            ammoPic.Left = rnd.Next(10, 890);
            ammoPic.Top = rnd.Next(50, 600);
            ammoPic.Tag = "ammo";
            this.Controls.Add(ammoPic);
            ammoPic.BringToFront();
            picPlayer.BringToFront();
        }

        private void shoot(string direct)
        {
            bullet shoot = new bullet();
            shoot.direction = direct;
            shoot.bulletLeft = picPlayer.Left + (picPlayer.Width / 2);
            shoot.bulletTop = picPlayer.Top + (picPlayer.Height / 2);
            shoot.mkBullet(this);
        }

        private void makeZombies(int count)
        {
            for (int i = 0; i < count; i++)
            {
                PictureBox zombie = new PictureBox();
                zombie.Tag = "zombie";
                zombie.Image = Properties.Resources.zdown;
                zombie.Left = rnd.Next(10, 900);
                zombie.Top = rnd.Next(60, 600);
                zombie.SizeMode = PictureBoxSizeMode.AutoSize;
                zombie.BackColor = Color.Transparent;
                this.Controls.Add(zombie);
                zombie.BringToFront();
                picPlayer.BringToFront();
            }
        }

        private void DropHealth()
        {
            if (this.Controls.OfType<PictureBox>().Count(pb => pb.Tag?.ToString() == "health") >= 1) return;

            PictureBox health = new PictureBox();
            health.Image = Properties.Resources.medical_kit;
            health.SizeMode = PictureBoxSizeMode.StretchImage;
            health.Size = new Size(40, 40);
            health.Left = rnd.Next(10, 890);
            health.Top = rnd.Next(50, 600);
            health.Tag = "health";
            this.Controls.Add(health);
            health.BringToFront();
            picPlayer.BringToFront();
        }

        private void StartWave()
        {
            // update UI
            lblRound.Text = "Round: " + waveNumber;
            lblKills.Text = "Kills: " + score;

            // Check if it's a boss round (every 5 rounds)
            if (waveNumber % 5 == 0)
            {
                SpawnBoss();
                bossActive = true;
            }
            else
            {
                makeZombies(zombiesPerWave);
                bossActive = false;
            }
        }

        private void NextWave()
        {
            waveNumber++;
            zombiesPerWave += 1;
            lblRound.Text = "Round: " + waveNumber;

            // small delay before starting next wave to give player breathing room
            Task.Delay(1000).ContinueWith(_ =>
            {
                this.Invoke((Action)(() =>
                {
                    StartWave();
                }));
            });
        }



        private void SpawnBoss()
        {
           //MessageBox.Show("⚠️ Boss Incoming! Round " + waveNumber + " ⚠️", "Boss Fight");
           //probably need to rebuild the solution and put it back up on git hub
            PictureBox boss = new PictureBox();
            boss.Tag = "boss";
            boss.Image = Properties.Resources.Zombie_Boss; // <-- add your own boss sprite here
            boss.SizeMode = PictureBoxSizeMode.StretchImage;
            boss.Size = new Size(160, 160);
            boss.Left = rnd.Next(10, 900);
            boss.Top = rnd.Next(60, 600);
            boss.BackColor = Color.Transparent;
            this.Controls.Add(boss);
            boss.BringToFront();
            picPlayer.BringToFront();

            bossHealth = 10; // how many hits it takes to kill boss
        }
    }
}
