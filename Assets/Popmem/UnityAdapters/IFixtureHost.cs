using System;
using Popmem.Application;
namespace Popmem.UnityAdapters
{
    // Presenter dependency is the application-command boundary, not scene searches or a global singleton.
    public interface IFixtureHost
    {
        SessionApplication App { get; }
        LaunchSettings Settings { get; }
        DurableDummyTransport Transport { get; }
        FixedFixture Fixture { get; }
        bool Loading { get; }
        void Execute(Action action);
        void Launch(bool restore);
        void Checkpoint();
        void Finish();
        void Rescue();
        void Complete();
        void Quit();
    }
}
