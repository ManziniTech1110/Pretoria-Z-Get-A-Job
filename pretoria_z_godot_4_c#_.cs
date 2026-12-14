// 12 August 2026 started setting up the main godot 4 c# script for Pretoria Z: Get a Job
// Lethabo Manzini - ManDATA TECHzini 
// Email: manzinile06@gmail.com | GitHub: github.com/ManziniTech1110
// Attach PretoriaGameManager.cs to a Node3D in Godot 4 (.NET) and press F5 to play
using Godot;
using System;
using System.Collections.Generic;

namespace ManDATATECHzini.PretoriaZ
{
    public partial class PretoriaGameManager : Node3D
    {
        // 15 August 2026 put my main targets and timers in a dictionary so i don't repeat too many separate fields
        private Dictionary<string, float> stats = new Dictionary<string, float>
        {
            { "skills", 0 },
            { "rands", 0 },
            { "reqSkills", 500 },
            { "reqRands", 800 },
            { "timeLeft", 30.0f },
            { "totalTime", 30.0f },
            { "choiceTimer", 5.0f },
            { "unemp", 60.0f }
        };

        private readonly float[] lanes = { -2.6f, 0f, 2.6f };
        private int currentLane = 1;
        private float playerY = 0f;
        private float verticalVelocity = 0f;
        private bool isJumping = false;

        private bool isPaused = false;
        private bool isGameOver = false;
        private float slowTimer = 0f;
        private float spawnTimer = 0.5f;
        private string activeChoiceId = "";

        private MeshInstance3D runnerMesh;
        private Label3D hudLabel;
        private readonly List<(Node3D node, string kind, bool isJumpCoin)> obstacles = new();
        private readonly Random rng = new();

        public override void _Ready()
        {
            BuildScene();
            SelectGraduate("lethabo");
        }

        // 18 August 2026 build the 3d camera, light, Pretoria road, runner and floating hud in code so it runs immediately
        private void BuildScene()
        {
            var cam = new Camera3D { Position = new Vector3(0, 4.8f, 9.5f) };
            cam.RotationDegrees = new Vector3(-16f, 0, 0);
            AddChild(cam);

            var sun = new DirectionalLight3D { RotationDegrees = new Vector3(-50f, 30f, 0) };
            AddChild(sun);

            var road = new MeshInstance3D
            {
                Mesh = new BoxMesh { Size = new Vector3(8.4f, 0.2f, 220f) },
                Position = new Vector3(0, -0.1f, -95f),
                MaterialOverride = new StandardMaterial3D { AlbedoColor = new Color(0.12f, 0.16f, 0.23f) }
            };
            AddChild(road);

            runnerMesh = new MeshInstance3D
            {
                Mesh = new CapsuleMesh { Radius = 0.42f, Height = 1.6f },
                Position = new Vector3(0, 0.8f, 0),
                MaterialOverride = new StandardMaterial3D { AlbedoColor = new Color(0.06f, 0.72f, 0.50f) }
            };
            AddChild(runnerMesh);

            hudLabel = new Label3D
            {
                Position = new Vector3(0, 3.3f, 0),
                PixelSize = 0.012f,
                Billboard = BaseMaterial3D.BillboardModeEnum.Enabled
            };
            AddChild(hudLabel);
        }

        // 19 August 2026 added the three rainbow nation graduates with their starting bonuses
        public void SelectGraduate(string who)
        {
            foreach (var item in obstacles)
                item.node.QueueFree();
            obstacles.Clear();

            isGameOver = false;
            isPaused = false;
            slowTimer = 0f;
            currentLane = 1;
            playerY = 0f;
            verticalVelocity = 0f;
            isJumping = false;
            if (runnerMesh != null)
                runnerMesh.Position = new Vector3(lanes[currentLane], 0.8f, 0f);

            stats["skills"] = who == "yusuf" ? 25 : (who == "lethabo" ? 2 : 0);
            stats["rands"] = who == "jan" ? 50 : 0;
            stats["totalTime"] = who == "lethabo" ? 35.0f : 30.0f;
            stats["timeLeft"] = stats["totalTime"];
            stats["choiceTimer"] = 5.0f;

            GD.Print($"Started run as {who} | Skills: {stats["skills"]} | Suit Cash: R{stats["rands"]}");
        }

        // 22 August 2026 wired keyboard input for lane switching, jumping, and answering crossroads choices (Y/N)
        public override void _Input(InputEvent @event)
        {
            if (@event is InputEventKey key && key.Pressed && !key.Echo)
            {
                if (isPaused)
                {
                    if (key.Keycode == Key.Y) ApplyChoice(activeChoiceId, true);
                    else if (key.Keycode == Key.N) ApplyChoice(activeChoiceId, false);
                    return;
                }

                if (isGameOver)
                {
                    if (key.Keycode == Key.R) SelectGraduate("lethabo");
                    return;
                }

                if (key.Keycode == Key.A || key.Keycode == Key.Left)
                    currentLane = Math.Max(0, currentLane - 1);
                else if (key.Keycode == Key.D || key.Keycode == Key.Right)
                    currentLane = Math.Min(2, currentLane + 1);
                else if ((key.Keycode == Key.W || key.Keycode == Key.Up || key.Keycode == Key.Space) && !isJumping)
                {
                    isJumping = true;
                    verticalVelocity = 12.5f;
                }
            }
        }

        // 24 August 2026 exposed current speed so pothole slowdowns actually affect movement
        public float GetCurrentSpeed()
        {
            float baseSpeed = 23f + (1f - stats["timeLeft"] / stats["totalTime"]) * 6f;
            return slowTimer > 0f ? baseSpeed * 0.56f : baseSpeed;
        }

        public void HitObject(string kind, bool isJumpCoin)
        {
            if (isGameOver) return;

            if (kind == "coin")
            {
                stats["skills"] += isJumpCoin ? 45 : 15;
                stats["rands"] += isJumpCoin ? 75 : 20;
                GD.Print(isJumpCoin ? "Jump Bonus! +45 Skills | +R75" : "+15 Skills | +R20");
            }
            else if (kind == "pothole")
            {
                stats["rands"] = Math.Max(0, stats["rands"] - 50);
                stats["skills"] = Math.Max(0, stats["skills"] - 20);
                slowTimer = 1.6f;
                GD.Print("Hit pothole! -R50 | -20 Skills | Slowed");
            }
            else if (kind == "tsotsi")
            {
                stats["rands"] = 0;
                EndRun(false, "You were robbed all of your money, late for the interview, rejected.");
            }
            else if (kind == "club")
            {
                EndRun(false, "Drunk, you're rejected.");
            }
        }

        // 29 August 2026 matched the exact HTML crossroads outcomes for both YES and NO
        public void ApplyChoice(string choiceId, bool accepted)
        {
            isPaused = false;

            switch (choiceId)
            {
                case "forex_scam":
                    if (accepted)
                    {
                        stats["rands"] = 0;
                        EndRun(false, "Scammed by VIP Forex signals — rejected.");
                    }
                    else
                    {
                        stats["skills"] += 20;
                    }
                    break;

                case "fake_cert":
                    if (accepted)
                        EndRun(false, "Fraud detected during interview — rejected.");
                    else
                        stats["skills"] += 25;
                    break;

                case "coding_hub":
                    if (accepted)
                    {
                        stats["rands"] = Math.Max(0, stats["rands"] - 40);
                        stats["skills"] += 110;
                    }
                    break;

                case "menlyn_freelance":
                    if (accepted)
                    {
                        stats["skills"] += 105;
                        stats["rands"] += 190;
                    }
                    break;
            }
        }

        private void SpawnWave()
        {
            int coinLane = rng.Next(0, 3);
            int hazLane = (coinLane + 1 + rng.Next(0, 2)) % 3;
            string[] hazards = { "pothole", "tsotsi", "club" };
            string hazKind = hazards[rng.Next(hazards.Length)];

            SpawnEntity("coin", lanes[coinLane], 0.7f, -95f, new Color(0.98f, 0.75f, 0.14f), false);
            Color hazColor = hazKind == "pothole" ? new Color(0.1f, 0.1f, 0.12f)
                           : hazKind == "tsotsi"  ? new Color(0.86f, 0.15f, 0.15f)
                                                  : new Color(0.55f, 0.22f, 0.85f);
            SpawnEntity(hazKind, lanes[hazLane], 0.6f, -95f, hazColor, false);
        }

        private void SpawnEntity(string kind, float x, float y, float z, Color color, bool isJumpCoin)
        {
            var mesh = new MeshInstance3D
            {
                Mesh = new BoxMesh { Size = kind == "pothole" ? new Vector3(1.5f, 0.15f, 1.5f) : new Vector3(0.9f, 1.2f, 0.9f) },
                Position = new Vector3(x, y, z),
                MaterialOverride = new StandardMaterial3D { AlbedoColor = color }
            };
            AddChild(mesh);
            obstacles.Add((mesh, kind, isJumpCoin));
        }

        // 4 September 2026 final game loop with lane movement, jumping, collision checks and Pretoria Tech HQ verdict
        public override void _Process(double delta)
        {
            if (isGameOver || isPaused) return;

            float dt = (float)delta;
            if (slowTimer > 0f) slowTimer -= dt;
            stats["timeLeft"] -= dt;
            stats["choiceTimer"] -= dt;
            spawnTimer -= dt;

            if (stats["timeLeft"] <= 0f)
            {
                stats["timeLeft"] = 0f;
                if (stats["skills"] < stats["reqSkills"])
                    EndRun(false, "Underqualified at Pretoria Tech HQ — rejected.");
                else if (stats["rands"] < stats["reqRands"])
                    EndRun(false, "You look unprofessional, you were rejected.");
                else
                    EndRun(true, "HIRED AT PRETORIA TECH HQ!");
                return;
            }

            if (stats["choiceTimer"] <= 0f)
            {
                stats["choiceTimer"] = 5.0f;
                isPaused = true;
                string[] pool = { "forex_scam", "coding_hub", "fake_cert", "menlyn_freelance" };
                activeChoiceId = pool[rng.Next(pool.Length)];
                hudLabel.Text = $"CROSSROADS: {activeChoiceId.ToUpper()} — Press [Y] Accept or [N] Decline";
                GD.Print($"Pretoria Crossroads: {activeChoiceId} (Press Y or N)");
                return;
            }

            float speed = GetCurrentSpeed();

            // Smooth lane lerp and jump arc
            Vector3 pos = runnerMesh.Position;
            pos.X = Mathf.Lerp(pos.X, lanes[currentLane], Math.Min(1f, dt * 15f));
            if (isJumping)
            {
                playerY += verticalVelocity * dt;
                verticalVelocity -= 34f * dt;
                if (playerY <= 0f)
                {
                    playerY = 0f;
                    verticalVelocity = 0f;
                    isJumping = false;
                }
            }
            pos.Y = 0.8f + playerY;
            runnerMesh.Position = pos;

            if (spawnTimer <= 0f)
            {
                SpawnWave();
                spawnTimer = 1.25f;
            }

            for (int i = obstacles.Count - 1; i >= 0; i--)
            {
                var item = obstacles[i];
                Vector3 oPos = item.node.Position;
                oPos.Z += speed * dt;
                item.node.Position = oPos;

                if (Math.Abs(oPos.Z) < 1.1f && Math.Abs(oPos.X - pos.X) < 1.0f && playerY < 1.1f)
                {
                    HitObject(item.kind, item.isJumpCoin);
                    item.node.QueueFree();
                    obstacles.RemoveAt(i);
                    if (isGameOver) return;
                }
                else if (oPos.Z > 12f)
                {
                    item.node.QueueFree();
                    obstacles.RemoveAt(i);
                }
            }

            hudLabel.Text = $"Time: {Math.Ceiling(stats["timeLeft"])}s | Skills: {stats["skills"]}/500 | Suit: R{stats["rands"]}/800";
        }

        private void EndRun(bool hired, string msg)
        {
            isGameOver = true;
            stats["unemp"] = hired ? 59.5f : 61.0f;
            hudLabel.Text = $"{msg}\nYouth Unemp: {stats["unemp"]}% (Press R to Restart)";
            GD.Print($"{msg} | Youth Unemployment: {stats["unemp"]}%");
        }
    }
}