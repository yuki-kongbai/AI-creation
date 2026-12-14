using System;

namespace Dafeiyu;

public enum PetInstruction { ComeHere, Sit, Stand, Stay, Roam, WearHat }
public enum PetMode { Roam, Stay, Sitting, Coming }

public static class PetCommands
{
    // Whole utterances only: a sentence discussing an action must not execute it.
    public static bool TryParse(string text, out PetInstruction command)
    {
        string value = text.Trim().TrimStart('/').Trim().TrimEnd('。', '！', '!', '？', '?', ' ', '～', '~');
        if (value.StartsWith("大肥鱼，", StringComparison.Ordinal)) value = value[4..].Trim();
        else if (value.StartsWith("大肥鱼,", StringComparison.Ordinal)) value = value[4..].Trim();
        PetInstruction? result = value switch
        {
            "过来" or "来这里" or "到这里来" => PetInstruction.ComeHere,
            "坐下" => PetInstruction.Sit,
            "站起来" or "站起" => PetInstruction.Stand,
            "别动" or "不要动" => PetInstruction.Stay,
            "自由活动" or "自由走动" => PetInstruction.Roam,
            "戴好盆" or "戴回盆" or "把盆戴好" => PetInstruction.WearHat,
            _ => null
        };
        command = result ?? default; return result.HasValue;
    }
}

public sealed class Spring
{
    public double Value { get; set; }
    public double Velocity { get; set; }
    public double Target { get; set; }
    public double Stiffness { get; set; } = 190;
    public double Damping { get; set; } = 19;
    public void Impulse(double velocity) => Velocity += velocity;
    public void Step(double seconds)
    {
        double remaining = Math.Clamp(seconds, 0, .1);
        while (remaining > 0)
        {
            double dt = Math.Min(remaining, 1d / 240); remaining -= dt;
            Velocity += ((Target - Value) * Stiffness - Velocity * Damping) * dt;
            Value += Velocity * dt;
        }
    }
}

public sealed class PetMotion
{
    public PetMode Mode { get; private set; } = PetMode.Roam;
    public double TargetX { get; private set; }
    public double Velocity { get; private set; }
    public double Phase { get; private set; }
    public double WalkBlend { get; private set; }
    public int Direction { get; private set; } = 1;
    public readonly Spring Squash = new() { Stiffness = 240, Damping = 16 };
    public readonly Spring Head = new() { Stiffness = 150, Damping = 16 };
    public readonly Spring Hair = new() { Stiffness = 75, Damping = 10 };
    public readonly Spring Pot = new() { Stiffness = 65, Damping = 9 };
    public readonly Spring Sit = new() { Stiffness = 120, Damping = 21 };
    readonly Spring gait = new() { Stiffness = 100, Damping = 20 };
    double wanderRemaining = 3;
    readonly Random random = new();
    public void Command(PetInstruction command, double targetX = 0)
    {
        switch (command)
        {
            case PetInstruction.ComeHere: Mode = PetMode.Coming; TargetX = targetX; break;
            case PetInstruction.Sit: Mode = PetMode.Sitting; break;
            case PetInstruction.Stand: case PetInstruction.Stay: Mode = PetMode.Stay; break;
            case PetInstruction.Roam: Mode = PetMode.Roam; wanderRemaining = 0; break;
        }
        if (command == PetInstruction.Stay) { Velocity = 0; gait.Target = 0; }
    }
    public void Touch(double strength = 1) { Squash.Impulse(-1.3 * strength); Head.Impulse(10 * strength); Hair.Impulse(-17 * strength); }
    public void Land() { Squash.Impulse(-2.1); Head.Impulse(18); Hair.Impulse(-30); Pot.Impulse(28); }
    public double Step(double seconds, double x, double left, double right, bool pauseRoaming, bool held, bool falling, double dragTilt, bool petting, bool interactionPause = false)
    {
        double dt = Math.Clamp(seconds, 0, .05), desired = 0;
        if (!held && !falling && !interactionPause)
        {
            if (Mode == PetMode.Coming)
            {
                double target = Math.Clamp(TargetX, left, right), distance = target - x;
                if (Math.Abs(distance) < 2) { Mode = PetMode.Stay; Velocity = 0; }
                else desired = Math.Sign(distance) * Math.Min(44, Math.Abs(distance) * 4);
            }
            else if (Mode == PetMode.Roam && !pauseRoaming)
            {
                wanderRemaining -= dt;
                if (wanderRemaining <= 0)
                {
                    Direction = random.Next(2) == 0 ? -1 : 1;
                    wanderRemaining = 4 + random.NextDouble() * 5;
                }
                // A quiet pause between strolls keeps the character from pacing nonstop.
                desired = wanderRemaining > 2 ? Direction * 32 : 0;
            }
        }
        Velocity += (desired - Velocity) * (1 - Math.Exp(-dt * 12));
        if (held || falling || interactionPause || (Mode == PetMode.Roam && pauseRoaming) || Mode == PetMode.Sitting) Velocity = 0;
        double next = Math.Clamp(x + Velocity * dt, left, right);
        if ((next <= left && Velocity < 0) || (next >= right && Velocity > 0)) { Velocity = 0; Direction *= -1; }
        if (Math.Abs(Velocity) > 1) Direction = Velocity > 0 ? 1 : -1;
        Phase += Math.Abs(next - x) * (2 * Math.PI / 44.8);
        gait.Target = Math.Clamp(Math.Abs(Velocity) / 25, 0, 1); gait.Step(dt); WalkBlend = Math.Clamp(gait.Value, 0, 1);
        Sit.Target = Mode == PetMode.Sitting && !held && !falling ? 1 : 0; Sit.Step(dt);
        Head.Target = held ? Math.Clamp(dragTilt, -10, 10) : petting ? Math.Sin(Environment.TickCount64 * .006) * 3 : Math.Sin(Phase) * WalkBlend * 1.4;
        Head.Step(dt); Hair.Target = Head.Value * .65 - Velocity * .035; Hair.Step(dt);
        Pot.Target = Head.Value * .7; Pot.Step(dt); Squash.Step(dt);
        return next;
    }
}

public sealed class FallingProp
{
    public double X, Y, Vx, Vy, Angle, Spin;
    public bool Resting { get; private set; }
    public void Release(double vx, double vy) { Vx = Math.Clamp(vx, -500, 500); Vy = Math.Clamp(vy, -500, 500); Spin = Vx * .1; Resting = false; }
    public void Step(double seconds, double left, double right, double floor)
    {
        double remaining = Math.Clamp(seconds, 0, .1);
        while (remaining > 0)
        {
            double dt = Math.Min(remaining, 1d / 240); remaining -= dt;
            if (!Resting)
            {
                Vy += 1000 * dt; X += Vx * dt; Y += Vy * dt;
                if (X < left) { X = left; Vx = Math.Abs(Vx) * .4; }
                if (X > right) { X = right; Vx = -Math.Abs(Vx) * .4; }
                if (Y >= floor)
                {
                    Y = floor; Vy = -Math.Abs(Vy) * .34; Vx *= .68; Spin *= .5;
                    if (Math.Abs(Vy) < 16) { Vy = 0; Resting = true; }
                }
            }
            else { X = Math.Clamp(X, left, right); Y = floor; Vx *= Math.Exp(-dt * 9); X = Math.Clamp(X + Vx * dt, left, right); }
            // A damped upright basin stays usable instead of rolling off-screen.
            Spin += (-Angle * 35 - Spin * 7) * dt; Angle += Spin * dt;
        }
    }
}
