using BosonZ.Dados;

namespace BosonZ.Fisica;

/// <summary>
/// Massa invariante de um par de partículas, em unidades com c = 1:
/// M = √((E₁ + E₂)² − ‖p⃗₁ + p⃗₂‖²).
/// </summary>
public static class MassaInvariante
{
    /// <summary>
    /// A massa do par. Se o arredondamento dos dados deixar o quadrado da massa ligeiramente
    /// negativo, o resultado é 0 (como o <c>np.clip(..., 0, None)</c> da versão em Python).
    /// </summary>
    public static double Calcular(Muon a, Muon b)
    {
        var e = a.E + b.E;
        var px = a.Px + b.Px;
        var py = a.Py + b.Py;
        var pz = a.Pz + b.Pz;
        var quadrado = (e * e) - ((px * px) + (py * py) + (pz * pz));
        return Math.Sqrt(Math.Max(quadrado, 0));
    }

    public static double Calcular(Colisao c) => Calcular(c.Muon1, c.Muon2);
}
