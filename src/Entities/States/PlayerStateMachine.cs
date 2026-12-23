namespace AshesOfTheCrown.Entities.States;

public sealed class PlayerStateMachine
{
    public PlayerState CurrentState { get; private set; } = null!;

    public void Initialize(PlayerState initialState)
    {
        CurrentState = initialState;
        CurrentState.Enter();
    }

    public void ChangeState(PlayerState nextState)
    {
        if (CurrentState == nextState) return;
        CurrentState.Exit();
        CurrentState = nextState;
        CurrentState.Enter();
    }

    public void ForceState(PlayerState nextState)
    {
        if (CurrentState != null)
            CurrentState.Exit();

        CurrentState = nextState;
        CurrentState.Enter();
    }

    public void PhysicsUpdate(double delta)
    {
        CurrentState?.PhysicsUpdate(delta);
    }
}