namespace BosonZ.Fisica;

/// <summary>Valores de referência (Particle Data Group, 2024) e constantes físicas usadas no texto.</summary>
public static class Constantes
{
    /// <summary>Massas oficiais, em GeV.</summary>
    public const double MassaJpsi = 3.0969;

    public const double MassaUpsilon1S = 9.4604;
    public const double MassaZ = 91.1880;

    /// <summary>Largura natural oficial do Z, em GeV.</summary>
    public const double LarguraZ = 2.4955;

    public const double MassaProton = 0.93827; // GeV

    /// <summary>Constante de Planck reduzida, em GeV·s.</summary>
    public const double Hbar = 6.582e-25;

    public const double VelocidadeDaLuz = 3.0e8; // m/s
    public const double RaioProton = 0.84e-15; // m

    /// <summary>Vida média do Z pelo princípio da incerteza: τ = ħ / Γ, em segundos.</summary>
    public static double VidaMediaZ => Hbar / LarguraZ;

    /// <summary>Distância que a luz percorre durante a vida média do Z, em metros.</summary>
    public static double DistanciaDaLuz => VelocidadeDaLuz * VidaMediaZ;
}
