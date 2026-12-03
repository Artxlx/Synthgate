namespace Synthgate
{
    // Bāzes klase loģiskajiem vārtiem. Apakšklasēm jāuzraksta tikai Calculate().
    public abstract class Gate : LogicComponent
    {
        // Iestata apakšklases konstruktorā
        public GateType Type { get; protected set; }

        public override void Process()
        {
            Output.Data = Calculate();
        }

        protected abstract bool Calculate();
    }
}
