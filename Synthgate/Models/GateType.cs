namespace Synthgate
{
    public enum GateType
    {
        And,    // loģiskais UN: izeja true ja visi ieejas porti ir true
        Or,     // loģiskais VAI: izeja true ja vismaz viens ieejas ports ir true
        Not,    // loģiskais NĒ: invertē vienu ieeju (1→0, 0→1)
        Nand,   // AND invertēts: pretējs AND rezultāts
        Nor,    // OR invertēts: pretējs OR rezultāts
        Xor,    // ekskluzīvs VAI: true ja nepāra skaits ieeju ir true
        Xnor    // XOR invertēts: true ja pāra skaits ieeju ir true
    }
}
