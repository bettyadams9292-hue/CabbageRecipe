using HardGraft.Sim;
using UnityEngine;

namespace HardGraft.Game
{
    /// <summary>
    /// Draws one fighter. Until the MakeHuman bodies and the mocap clips are brought over, this is a jointed stand-in
    /// posed from the sim's state: guard and gait, each strike by its limb and animation, blocks, reactions, knockdowns
    /// and the clinch. Drawn between the last two sim steps, so movement is smooth on any screen rate
    /// (render/interp.ts).
    /// </summary>
    public class FighterView : MonoBehaviour
    {
        public Fighter fighter;
        Transform hips, chest, head, lUpperArm, lForeArm, rUpperArm, rForeArm, lThigh, lShin, rThigh, rShin;
        float yaw;
        float gait;
        float down;   // 0 standing .. 1 flat on the floor
        float speedSmooth;
        static Material skin;

        public static FighterView Create(Fighter f, Color top, Color bottom)
        {
            var go = new GameObject(f.name);
            var v = go.AddComponent<FighterView>();
            v.fighter = f;
            v.Build(top, bottom);
            v.yaw = f.fwd.Yaw * Mathf.Rad2Deg;
            return v;
        }

        static Material Mat(Color c)
        {
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            var m = new Material(shader) { color = c };
            m.SetFloat("_Smoothness", 0.25f);
            return m;
        }

        Transform Part(string n, Transform parent, Vector3 localPos, PrimitiveType shape, Vector3 scale, Vector3 meshOffset, Material mat)
        {
            var pivot = new GameObject(n).transform;
            pivot.SetParent(parent, false);
            pivot.localPosition = localPos;
            var mesh = GameObject.CreatePrimitive(shape);
            Destroy(mesh.GetComponent<Collider>());
            mesh.transform.SetParent(pivot, false);
            mesh.transform.localPosition = meshOffset;
            mesh.transform.localScale = scale;
            mesh.GetComponent<Renderer>().sharedMaterial = mat;
            return pivot;
        }

        void Build(Color top, Color bottom)
        {
            if (skin == null) skin = Mat(new Color(0.88f, 0.69f, 0.55f));
            var topM = Mat(top);
            var botM = Mat(bottom);
            var shoe = Mat(new Color(0.08f, 0.08f, 0.09f));
            hips = new GameObject("Hips").transform;
            hips.SetParent(transform, false);
            hips.localPosition = new Vector3(0, 0.95f, 0);
            var pelvis = Part("Pelvis", hips, Vector3.zero, PrimitiveType.Cube, new Vector3(0.34f, 0.18f, 0.2f), Vector3.zero, botM);
            chest = Part("Chest", hips, new Vector3(0, 0.08f, 0), PrimitiveType.Cube, new Vector3(0.4f, 0.5f, 0.22f), new Vector3(0, 0.27f, 0), topM);
            head = Part("Head", chest, new Vector3(0, 0.56f, 0), PrimitiveType.Sphere, new Vector3(0.22f, 0.26f, 0.24f), new Vector3(0, 0.12f, 0.01f), skin);
            lUpperArm = Part("LUpperArm", chest, new Vector3(-0.25f, 0.47f, 0), PrimitiveType.Capsule, new Vector3(0.11f, 0.16f, 0.11f), new Vector3(0, -0.15f, 0), topM);
            lForeArm = Part("LForeArm", lUpperArm, new Vector3(0, -0.3f, 0), PrimitiveType.Capsule, new Vector3(0.09f, 0.15f, 0.09f), new Vector3(0, -0.14f, 0), skin);
            rUpperArm = Part("RUpperArm", chest, new Vector3(0.25f, 0.47f, 0), PrimitiveType.Capsule, new Vector3(0.11f, 0.16f, 0.11f), new Vector3(0, -0.15f, 0), topM);
            rForeArm = Part("RForeArm", rUpperArm, new Vector3(0, -0.3f, 0), PrimitiveType.Capsule, new Vector3(0.09f, 0.15f, 0.09f), new Vector3(0, -0.14f, 0), skin);
            lThigh = Part("LThigh", hips, new Vector3(-0.1f, -0.05f, 0), PrimitiveType.Capsule, new Vector3(0.15f, 0.22f, 0.15f), new Vector3(0, -0.21f, 0), botM);
            lShin = Part("LShin", lThigh, new Vector3(0, -0.43f, 0), PrimitiveType.Capsule, new Vector3(0.12f, 0.22f, 0.12f), new Vector3(0, -0.2f, 0), botM);
            rThigh = Part("RThigh", hips, new Vector3(0.1f, -0.05f, 0), PrimitiveType.Capsule, new Vector3(0.15f, 0.22f, 0.15f), new Vector3(0, -0.21f, 0), botM);
            rShin = Part("RShin", rThigh, new Vector3(0, -0.43f, 0), PrimitiveType.Capsule, new Vector3(0.12f, 0.22f, 0.12f), new Vector3(0, -0.2f, 0), botM);
            Part("LFoot", lShin, new Vector3(0, -0.42f, 0.05f), PrimitiveType.Cube, new Vector3(0.11f, 0.07f, 0.26f), Vector3.zero, shoe);
            Part("RFoot", rShin, new Vector3(0, -0.42f, 0.05f), PrimitiveType.Cube, new Vector3(0.11f, 0.07f, 0.26f), Vector3.zero, shoe);
            _ = pelvis;
        }

        /// <summary>Place and pose for this render frame. `alpha` is how far between the last two sim steps we are.</summary>
        public virtual void Render(float alpha, float groundY, float dt)
        {
            var f = fighter;
            var p = Vector3.Lerp(GameData.ToUnity(f.prevPos), GameData.ToUnity(f.pos), alpha);
            p.y += groundY;
            transform.position = p;

            float wantYaw = (f.yawOverride ?? f.fwd.Yaw) * Mathf.Rad2Deg;
            yaw = Mathf.LerpAngle(yaw, wantYaw, 1 - Mathf.Exp(-18 * dt));
            transform.rotation = Quaternion.Euler(0, yaw, 0);

            float speed = new Vector2(f.vel.x, f.vel.z).magnitude;
            speedSmooth = Mathf.Lerp(speedSmooth, speed, 1 - Mathf.Exp(-10 * dt));
            if (f.hitstop == 0) gait += dt * (2.2f + speedSmooth * 1.6f) * Mathf.PI;

            Pose(dt);
        }

        static Quaternion E(float x, float y, float z) => Quaternion.Euler(x, y, z);

        void Pose(float dt)
        {
            var f = fighter;
            string s = f.state;
            float sp = Mathf.Clamp01(speedSmooth / 2.6f);
            float run = Mathf.Clamp01((speedSmooth - 2.8f) / 2.5f);
            float swing = Mathf.Sin(gait) * (25 + 30 * run) * sp;
            float breathe = Mathf.Sin(Time.time * 2.1f + f.id) * 1.5f;

            // Base: guard up, the walk underneath (a loose sway out of a fight, hands down).
            bool guard = f.target != null && f.SquaredUp || f.vitals.IsInCombat(f.now);
            Quaternion lua, lfa, rua, rfa;
            if (guard && run < 0.5f)
            {
                lua = E(-70, 0, 12); lfa = E(-105, 0, 0);
                rua = E(-55, 0, -14); rfa = E(-120, 0, 0);
            }
            else
            {
                lua = E(-swing * 0.8f, 0, 6); lfa = E(-20 - 40 * run, 0, 0);
                rua = E(swing * 0.8f, 0, -6); rfa = E(-20 - 40 * run, 0, 0);
            }
            var lt = E(swing, 0, 0);
            var rt = E(-swing, 0, 0);
            var ls = E(Mathf.Max(0, Mathf.Sin(gait + 1.2f)) * 40 * sp, 0, 0);
            var rs = E(Mathf.Max(0, Mathf.Sin(gait + 1.2f + Mathf.PI)) * 40 * sp, 0, 0);
            var ch = E((guard ? 8 : 2) + breathe + 8 * run, guard ? -12 : 0, 0);
            var hd = E(guard ? 4 : 0, guard ? 12 : 0, 0);
            float hipY = 0.95f - Mathf.Abs(Mathf.Sin(gait)) * 0.03f * sp - (guard ? 0.05f : 0);
            float lean = 0;
            float wantDown = 0;

            switch (s)
            {
                case "attack":
                    PoseAttack(ref lua, ref lfa, ref rua, ref rfa, ref lt, ref ls, ref rt, ref rs, ref ch, ref hd);
                    break;
                case "block":
                case "blockstun":
                    lua = E(-95, 0, 25); lfa = E(-130, 0, 0);
                    rua = E(-95, 0, -25); rfa = E(-130, 0, 0);
                    ch = E(14, 0, 0); hd = E(10, 0, 0);
                    if (s == "blockstun") lean = -6;
                    break;
                case "hitstun":
                case "stagger":
                case "guardbreak":
                case "parried":
                {
                    float k = f.stateDuration > 0 ? 1 - Mathf.Clamp01((float)f.stateFrame / f.stateDuration) : 0;
                    float power = f.lastHit != null ? f.lastHit.power : 0.6f;
                    float dir = f.lastHit != null ? f.lastHit.dir : 1;
                    lean = -dir * (s == "stagger" || s == "guardbreak" ? 28 : 16) * power * Mathf.Sin(k * Mathf.PI * 0.5f + 0.4f);
                    hd = E(-25 * k * dir, (f.lastHit?.side ?? 0) * 30 * k, 0);
                    if (s == "parried" || s == "guardbreak") { lua = E(-20, 0, 50); rua = E(-20, 0, -50); lfa = rfa = E(-20, 0, 0); }
                    break;
                }
                case "dodge":
                    ch = E(22, 0, 0); hipY -= 0.18f; lean = -8;
                    break;
                case "jump":
                    lt = E(-60, 0, 0); ls = E(90, 0, 0); rt = E(-30, 0, 0); rs = E(70, 0, 0);
                    break;
                case "knockdown":
                case "ko":
                    wantDown = 1;
                    break;
                case "getup":
                    wantDown = 1 - Mathf.Clamp01((float)f.stateFrame / Mathf.Max(1, f.stateDuration));
                    break;
                case "clinch_hold":
                case "clinched":
                    lua = E(-80, 0, 25); lfa = E(-70, 0, 0); rua = E(-80, 0, -25); rfa = E(-70, 0, 0);
                    ch = E(28, 0, 0); hipY -= 0.06f;
                    break;
                case "ground_top":
                    wantDown = 0.55f; ch = E(40, 0, 0);
                    break;
                case "ground_bottom":
                    wantDown = 1;
                    break;
            }

            down = Mathf.MoveTowards(down, wantDown, dt * (wantDown > down ? 5f : 2.5f));
            hips.localPosition = new Vector3(0, Mathf.Lerp(hipY, 0.14f, down), Mathf.Lerp(0, -0.6f, down));
            hips.localRotation = E(Mathf.Lerp(lean, -85, down), 0, 0);
            float t = 1 - Mathf.Exp(-30 * dt);
            chest.localRotation = Quaternion.Slerp(chest.localRotation, ch, t);
            head.localRotation = Quaternion.Slerp(head.localRotation, hd, t);
            lUpperArm.localRotation = Quaternion.Slerp(lUpperArm.localRotation, lua, t);
            lForeArm.localRotation = Quaternion.Slerp(lForeArm.localRotation, lfa, t);
            rUpperArm.localRotation = Quaternion.Slerp(rUpperArm.localRotation, rua, t);
            rForeArm.localRotation = Quaternion.Slerp(rForeArm.localRotation, rfa, t);
            lThigh.localRotation = Quaternion.Slerp(lThigh.localRotation, lt, t);
            lShin.localRotation = Quaternion.Slerp(lShin.localRotation, ls, t);
            rThigh.localRotation = Quaternion.Slerp(rThigh.localRotation, rt, t);
            rShin.localRotation = Quaternion.Slerp(rShin.localRotation, rs, t);
        }

        /// <summary>A strike: wind up through startup, out on the active frames, back through recovery.</summary>
        void PoseAttack(ref Quaternion lua, ref Quaternion lfa, ref Quaternion rua, ref Quaternion rfa,
            ref Quaternion lt, ref Quaternion ls, ref Quaternion rt, ref Quaternion rs, ref Quaternion ch, ref Quaternion hd)
        {
            var m = fighter.move;
            if (m == null) return;
            float ext;
            if (m.frame < m.startup) ext = Mathf.SmoothStep(0, 1, (float)m.frame / m.startup) * 0.85f - 0.15f * Mathf.Sin(Mathf.PI * m.frame / m.startup);
            else if (m.frame < m.startup + m.active) ext = 1;
            else ext = 1 - Mathf.SmoothStep(0, 1, (float)(m.frame - m.startup - m.active) / Mathf.Max(1, m.recovery));
            string anim = m.data.anim;
            string limb = m.data.limb;
            bool rear = limb == "rearHand" || limb == "rearFoot";
            float twist = (rear ? 1 : -1) * 25 * ext;

            switch (anim)
            {
                case "jab":
                case "cross":
                case "overhand":
                case "body_shot":
                case "ground_punch":
                case "dash_strike":
                {
                    float pitch = anim == "body_shot" ? -70 : anim == "overhand" ? -120 : -88;
                    var arm = E(Mathf.Lerp(-60, pitch, ext), 0, 0);
                    var fore = E(Mathf.Lerp(-115, -5, ext), 0, 0);
                    if (rear) { rua = arm; rfa = fore; } else { lua = arm; lfa = fore; }
                    ch = E(10 + 6 * ext, twist, 0);
                    break;
                }
                case "hook":
                case "haymaker":
                case "spin_backfist":
                case "elbow":
                case "clinch_elbow":
                {
                    float side = rear ? -1 : 1;
                    var arm = E(-85, 0, side * Mathf.Lerp(20, 80, ext));
                    var fore = E(anim == "elbow" || anim == "clinch_elbow" ? -140 : -95, 0, 0);
                    if (rear) { rua = arm * E(0, -60 * ext, 0); rfa = fore; } else { lua = arm * E(0, 60 * ext, 0); lfa = fore; }
                    ch = E(12, twist * 1.6f, 0);
                    break;
                }
                case "uppercut":
                case "clinch_uppercut":
                {
                    var arm = E(Mathf.Lerp(-20, -150, ext), 0, 0);
                    var fore = E(-90, 0, 0);
                    if (rear) { rua = arm; rfa = fore; } else { lua = arm; lfa = fore; }
                    ch = E(Mathf.Lerp(20, -5, ext), twist, 0);
                    break;
                }
                case "headbutt":
                case "clinch_headbutt":
                    ch = E(Mathf.Lerp(0, 35, ext), 0, 0);
                    hd = E(Mathf.Lerp(-15, 30, ext), 0, 0);
                    break;
                case "shove":
                case "grab":
                case "shoot":
                case "throw":
                case "takedown":
                case "submission":
                {
                    var arm = E(Mathf.Lerp(-60, -90, ext), 0, 0);
                    lua = arm * E(0, 0, 10); rua = arm * E(0, 0, -10);
                    lfa = rfa = E(Mathf.Lerp(-100, -15, ext), 0, 0);
                    ch = E(anim == "shoot" || anim == "takedown" ? 45 * ext : 15 * ext, 0, 0);
                    break;
                }
                case "knee":
                case "clinch_knee":
                {
                    var thigh = E(Mathf.Lerp(0, -95, ext), 0, 0);
                    var shin = E(Mathf.Lerp(0, 120, ext), 0, 0);
                    if (rear) { rt = thigh; rs = shin; } else { lt = thigh; ls = shin; }
                    ch = E(15, 0, 0);
                    break;
                }
                case "roundhouse":
                case "low_kick":
                case "spin_kick":
                case "side_kick":
                case "axe_kick":
                case "front_kick":
                case "teep":
                case "getup_kick":
                default:
                {
                    bool kick = limb == "leadFoot" || limb == "rearFoot" || anim.Contains("kick") || anim == "teep";
                    if (!kick) break;
                    float height = anim == "low_kick" ? -45 : anim == "axe_kick" ? -120 : -90;
                    float roll = anim == "roundhouse" || anim == "low_kick" || anim == "spin_kick" ? (rear ? 1 : -1) * 70 * ext : 0;
                    var thigh = E(Mathf.Lerp(0, height, ext), 0, roll);
                    var shin = E(Mathf.Lerp(100, anim == "front_kick" || anim == "teep" || anim == "side_kick" ? 0 : 15, ext), 0, 0);
                    if (rear) { rt = thigh; rs = shin; } else { lt = thigh; ls = shin; }
                    ch = E(-18 * ext, twist, 0);
                    break;
                }
            }
            if (anim == "finisher")
            {
                rua = E(Mathf.Lerp(-150, -60, ext), 0, 0); rfa = E(-20, 0, 0);
                ch = E(Mathf.Lerp(-10, 30, ext), -30 * ext, 0);
            }
        }
    }
}
