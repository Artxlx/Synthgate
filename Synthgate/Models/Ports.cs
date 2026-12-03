namespace Synthgate
{
    // Ports ir klase, nevis bool, lai vēlāk var pievienot nosaukumu, savienojumu utt.

    public class InputPort
    {
        // true = 1, false = 0
        public bool Data { get; set; }

        // Kur zīmēt savienojuma punktu
        public double X { get; set; }
        public double Y { get; set; }
    }

    public class OutputPort
    {
        // Aprēķina Process()
        public bool Data { get; set; }

        public double X { get; set; }
        public double Y { get; set; }
    }
}
