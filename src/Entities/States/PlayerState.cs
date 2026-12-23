using AshesOfTheCrown.Entities.Player;

namespace AshesOfTheCrown.Entities.States;

public abstract class PlayerState
{
    protected readonly PlayerController Player;
    protected readonly PlayerStateMachine Machine;
    protected float StateTime;

    protected PlayerState(PlayerController player, PlayerStateMachine machine)
    {
        Player = player;
        Machine = machine;
    }

    public virtual void Enter() { StateTime = 0f; }
    public virtual void Exit() { }
    public virtual void PhysicsUpdate(double delta) { StateTime += (float)delta; }
}