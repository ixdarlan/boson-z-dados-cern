using System.Numerics;

namespace BosonZ.Fisica;

/// <summary>
/// Perfil de Voigt: a convolução de uma gaussiana (resolução do detector, σ) com uma Breit-Wigner,
/// ou lorentziana (largura natural, meia largura γ). É o <c>scipy.special.voigt_profile</c>.
/// </summary>
/// <remarks>
/// V(x; σ, γ) = Re[w(z)] / (σ√(2π)), com z = (x + iγ) / (σ√2), em que w é a função de Faddeeva,
/// w(z) = e^(−z²) erfc(−iz). A função w é calculada pela aproximação racional de Weideman (1994),
/// com 36 termos, que tem erro relativo da ordem de 10⁻¹³ no semiplano superior (Im z ≥ 0).
/// </remarks>
public static class Voigt
{
    private const int Termos = 36;
    private static readonly double L = Math.Sqrt(Termos / Math.Sqrt(2));
    private static readonly double[] Coeficientes = CalcularCoeficientes();

    /// <summary>Densidade do perfil de Voigt em <paramref name="x"/> (integral 1 na reta).</summary>
    /// <param name="x">Distância ao centro do pico.</param>
    /// <param name="sigma">Desvio padrão da gaussiana (maior que 0).</param>
    /// <param name="gama">Meia largura a meia altura da lorentziana (maior ou igual a 0).</param>
    public static double Perfil(double x, double sigma, double gama)
    {
        if (sigma <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(sigma), "σ precisa ser positivo.");
        }

        var z = new Complex(x, gama) / (sigma * Math.Sqrt(2));
        return Faddeeva(z).Real / (sigma * Math.Sqrt(2 * Math.PI));
    }

    /// <summary>Função de Faddeeva w(z) = e^(−z²) erfc(−iz), para Im z ≥ 0.</summary>
    public static Complex Faddeeva(Complex z)
    {
        if (z.Imaginary < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(z), "Só vale para Im z ≥ 0.");
        }

        var denominador = L - (Complex.ImaginaryOne * z);
        var zeta = (L + (Complex.ImaginaryOne * z)) / denominador;

        // Horner: p(ζ) = a₁ + a₂ζ + … + a_N ζ^(N−1)
        var p = Complex.Zero;
        for (var n = Termos - 1; n >= 0; n--)
        {
            p = (p * zeta) + Coeficientes[n];
        }

        return (2 * p / (denominador * denominador)) + (1 / Math.Sqrt(Math.PI) / denominador);
    }

    /// <summary>Coeficientes a₁ … a_N de Weideman, pela transformada de Fourier discreta de f(t).</summary>
    private static double[] CalcularCoeficientes()
    {
        const int m = 2 * Termos;
        const int m2 = 2 * m;

        // f[0] = 0; f[j] para k = j − m, j = 1 … 2m − 1
        var f = new double[m2];
        for (var j = 1; j < m2; j++)
        {
            var k = j - m;
            var t = L * Math.Tan(k * Math.PI / m / 2);
            f[j] = Math.Exp(-t * t) * ((L * L) + (t * t));
        }

        // fftshift (desloca metade) seguido da DFT; só a parte real dos termos 1 … N interessa
        var coeficientes = new double[Termos];
        for (var n = 1; n <= Termos; n++)
        {
            var soma = 0.0;
            for (var j = 0; j < m2; j++)
            {
                var g = f[(j + m) % m2];
                soma += g * Math.Cos(2 * Math.PI * j * n / m2);
            }

            coeficientes[n - 1] = soma / m2;
        }

        return coeficientes;
    }
}
