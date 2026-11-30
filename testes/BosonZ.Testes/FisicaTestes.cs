using System.Numerics;
using BosonZ.Dados;
using BosonZ.Fisica;

namespace BosonZ.Testes;

/// <summary>Os cálculos com dados sintéticos de resposta conhecida.</summary>
public class FisicaTestes
{
    private const double MassaDoMuon = 0.1056584;

    // ---------- Massa invariante ----------

    /// <summary>Partícula de massa M parada que se desintegra em dois múons, em direções opostas.</summary>
    private static (Muon, Muon) Desintegrar(double massa, double theta, double phi)
    {
        var e = massa / 2;
        var p = Math.Sqrt((e * e) - (MassaDoMuon * MassaDoMuon));
        var (px, py, pz) = (p * Math.Sin(theta) * Math.Cos(phi), p * Math.Sin(theta) * Math.Sin(phi), p * Math.Cos(theta));
        return (new Muon(e, px, py, pz, 1), new Muon(e, -px, -py, -pz, -1));
    }

    /// <summary>Aplica um boost de Lorentz com velocidade β na direção z.</summary>
    private static Muon Impulsionar(Muon m, double beta)
    {
        var gama = 1 / Math.Sqrt(1 - (beta * beta));
        return m with { E = gama * (m.E + (beta * m.Pz)), Pz = gama * (m.Pz + (beta * m.E)) };
    }

    [Theory]
    [InlineData(3.0969)]
    [InlineData(9.4604)]
    [InlineData(91.188)]
    public void MassaDeUmParEmRepousoEAMassaDaParticula(double massa)
    {
        var (a, b) = Desintegrar(massa, 0.7, 2.1);
        Assert.Equal(massa, MassaInvariante.Calcular(a, b), 1e-10);
    }

    [Theory]
    [InlineData(0.3)]
    [InlineData(0.9)]
    [InlineData(0.999)]
    public void MassaNaoMudaComAVelocidade(double beta)
    {
        var (a, b) = Desintegrar(91.188, 1.1, -0.4);
        Assert.Equal(91.188, MassaInvariante.Calcular(Impulsionar(a, beta), Impulsionar(b, beta)), 1e-8);
    }

    [Fact]
    public void QuadradoNegativoPorArredondamentoViraZero()
    {
        // dois múons quase paralelos, com energias arredondadas para baixo
        var a = new Muon(5.0000, 0, 0, 5.0001, 1);
        var b = new Muon(3.0000, 0, 0, 3.0001, -1);
        Assert.Equal(0, MassaInvariante.Calcular(a, b));
    }

    // ---------- Histograma ----------

    [Fact]
    public void LinspaceComoONumPy()
    {
        var bordas = Histograma.Linspace(70, 110, 81);
        Assert.Equal(81, bordas.Length);
        Assert.Equal(70, bordas[0]);
        Assert.Equal(110, bordas[^1]);
        Assert.Equal(0.5, bordas[1] - bordas[0]);
        Assert.Equal(90, bordas[40]);
    }

    [Fact]
    public void LogspaceCobreDeZeroVirgulaTresATrezentos()
    {
        var bordas = Histograma.Logspace(0.3, 300, 500);
        Assert.Equal(0.3, bordas[0], 1e-12);
        Assert.Equal(300, bordas[^1], 1e-9);
        // passo constante em escala log: 3 décadas em 499 intervalos
        Assert.Equal(Math.Pow(10, 3.0 / 499), bordas[250] / bordas[249], 1e-12);
    }

    [Fact]
    public void ContarFechaOUltimoIntervaloEIgnoraForaDoAlcance()
    {
        double[] bordas = [0, 1, 2, 3];
        var contagem = Histograma.Contar([-0.1, 0, 0.5, 1, 1.99, 2, 3, 3.01, double.NaN], bordas);
        Assert.Equal([2, 2, 2], contagem);
    }

    [Fact]
    public void ErroDePoissonUsaUmNosIntervalosVazios() =>
        Assert.Equal([1, 1, 2, 10], Histograma.ErrosDePoisson([0, 1, 4, 100]));

    // ---------- Perfil de Voigt ----------

    [Fact]
    public void FaddeevaBateComValoresConhecidos()
    {
        // w(i) = erfcx(1); no eixo real, Re w(x) = exp(−x²) e Im w(x) = (2/√π)·F(x), com F a função de Dawson
        Assert.Equal(0.42758357615580700, Voigt.Faddeeva(Complex.ImaginaryOne).Real, 1e-12);
        Assert.Equal(Math.Exp(-1), Voigt.Faddeeva(1).Real, 1e-12);
        Assert.Equal(2 / Math.Sqrt(Math.PI) * 0.53807950691276841, Voigt.Faddeeva(1).Imaginary, 1e-12);
        Assert.Equal(1, Voigt.Faddeeva(0).Real, 1e-12);
    }

    [Fact]
    public void SemLarguraNaturalOPerfilEUmaGaussiana()
    {
        const double sigma = 1.2;
        foreach (var x in new[] { 0.0, 0.5, 1.7, 3.0 })
        {
            var gaussiana = Math.Exp(-0.5 * x * x / (sigma * sigma)) / (sigma * Math.Sqrt(2 * Math.PI));
            Assert.Equal(gaussiana, Voigt.Perfil(x, sigma, 0), 1e-12);
        }
    }

    [Fact]
    public void ComResolucaoMuitoFinaOPerfilEUmaBreitWigner()
    {
        const double gama = 1.25; // meia largura
        foreach (var x in new[] { 0.0, 1.0, 4.0 })
        {
            var lorentziana = gama / Math.PI / ((x * x) + (gama * gama));
            Assert.Equal(lorentziana, Voigt.Perfil(x, 1e-4, gama), 1e-6);
        }
    }

    [Fact]
    public void PerfilTemAreaUm()
    {
        // integra de −2000 a 2000 pela regra do trapézio; a cauda lorentziana que falta é ≈ γ/(π·2000)
        const double sigma = 1.17, gama = 1.415;
        var x = Histograma.Linspace(-2000, 2000, 400_001);
        var area = 0.0;
        for (var i = 1; i < x.Length; i++)
        {
            area += 0.5 * (x[i] - x[i - 1]) * (Voigt.Perfil(x[i], sigma, gama) + Voigt.Perfil(x[i - 1], sigma, gama));
        }

        Assert.Equal(1 - (2 * gama / Math.PI / 2000), area, 1e-6);
    }

    // ---------- Mínimos quadrados ----------

    [Fact]
    public void AjusteDeRetaDaOResultadoExato()
    {
        // y = 2 + 3x com pesos diferentes: o ajuste tem de dar a reta exata, com χ² = 0
        double[] x = [0, 1, 2, 3, 4, 5];
        var y = x.Select(v => 2 + (3 * v)).ToArray();
        double[] erros = [1, 2, 1, 0.5, 1, 3];
        var ajuste = MinimosQuadrados.Ajustar(x, y, erros, (v, p) => p[0] + (p[1] * v), [0, 0]);
        Assert.Equal(2, ajuste.Parametros[0], 1e-9);
        Assert.Equal(3, ajuste.Parametros[1], 1e-9);
        Assert.True(ajuste.Qui2 < 1e-15);
    }

    [Fact]
    public void CovarianciaDaRetaBateComAFormulaAnalitica()
    {
        // para y = a + b·x com pesos w = 1/σ²: var(b) = S/Δ e var(a) = Sxx/Δ, Δ = S·Sxx − Sx²
        double[] x = [1, 2, 3, 4, 5, 6, 7];
        double[] y = [2.1, 3.9, 6.2, 7.8, 10.1, 12.2, 13.8];
        double[] erros = [0.2, 0.3, 0.2, 0.4, 0.2, 0.3, 0.2];
        var ajuste = MinimosQuadrados.Ajustar(x, y, erros, (v, p) => p[0] + (p[1] * v), [0, 1]);

        var w = erros.Select(e => 1 / (e * e)).ToArray();
        var s = w.Sum();
        var sx = w.Zip(x, (a, b) => a * b).Sum();
        var sxx = w.Zip(x, (a, b) => a * b * b).Sum();
        var delta = (s * sxx) - (sx * sx);
        Assert.Equal(Math.Sqrt(sxx / delta), ajuste.Erros[0], 1e-6);
        Assert.Equal(Math.Sqrt(s / delta), ajuste.Erros[1], 1e-6);
    }

    [Fact]
    public void LimitesSaoRespeitados()
    {
        // o melhor ajuste sem limites seria p = 5, mas o limite superior é 3
        double[] x = [0, 1, 2, 3];
        double[] y = [5, 5, 5, 5];
        var ajuste = MinimosQuadrados.Ajustar(x, y, [1, 1, 1, 1], (_, p) => p[0], [1], [0], [3]);
        Assert.Equal(3, ajuste.Parametros[0]);
    }

    // ---------- Picos sintéticos ----------

    /// <summary>
    /// Massas sintéticas com a densidade <paramref name="densidade"/> entre <paramref name="inicio"/> e
    /// <paramref name="fim"/>, tiradas pelos quantis (sem sorteio): o histograma sai quase igual ao esperado.
    /// </summary>
    private static double[] AmostraPorQuantis(Func<double, double> densidade, double inicio, double fim, int n)
    {
        var grade = Histograma.Linspace(inicio, fim, 200_001);
        var acumulada = new double[grade.Length];
        for (var i = 1; i < grade.Length; i++)
        {
            acumulada[i] = acumulada[i - 1] + (0.5 * (grade[i] - grade[i - 1]) * (densidade(grade[i]) + densidade(grade[i - 1])));
        }

        var total = acumulada[^1];
        var massas = new double[n];
        var j = 1;
        for (var k = 0; k < n; k++)
        {
            var alvo = (k + 0.5) / n * total;
            while (acumulada[j] < alvo)
            {
                j++;
            }

            var fracao = (alvo - acumulada[j - 1]) / (acumulada[j] - acumulada[j - 1]);
            massas[k] = grade[j - 1] + (fracao * (grade[j] - grade[j - 1]));
        }

        return massas;
    }

    private static double Integral(Func<double, double> f, double inicio, double fim)
    {
        var x = Histograma.Linspace(inicio, fim, 100_001);
        var soma = 0.0;
        for (var i = 1; i < x.Length; i++)
        {
            soma += 0.5 * (x[i] - x[i - 1]) * (f(x[i]) + f(x[i - 1]));
        }

        return soma;
    }

    [Fact]
    public void PicoGaussianoRecuperaAMassa()
    {
        // J/ψ sintético: gaussiana em 3,0969 GeV com σ = 0,03 GeV sobre um fundo plano
        const double massa = 3.0969, sigma = 0.03;
        var massas = AmostraPorQuantis(
            x => (40 * Math.Exp(-0.5 * Math.Pow((x - massa) / sigma, 2))) + 1, 2.8, 3.4, 20_000);
        var pico = PicoGaussiano.Ajustar(massas, 2.8, 3.4, 3.1);
        Assert.Equal(massa, pico.Massa.Valor, 0.001);
        Assert.Equal(sigma, pico.Largura, 0.002);
        Assert.InRange(pico.Massa.Erro, 1e-5, 1e-3);
    }

    [Fact]
    public void PicoZRecuperaLarguraNaturalEResolucao()
    {
        // Z sintético com os valores oficiais: M = 91,188, Γ = 2,4955 e σ = 1,2 GeV, mais fundo exponencial
        // eventos por GeV: 5.000 Z no total e um fundo de 40·e^(−0,05(x − 70)) por GeV (20 por intervalo de 0,5 GeV)
        double Densidade(double x) => (5000 * Voigt.Perfil(x - 91.188, 1.2, 2.4955 / 2)) + (40 * Math.Exp(-0.05 * (x - 70)));

        var picoNaJanela = 5000 * Integral(x => Voigt.Perfil(x - 91.188, 1.2, 2.4955 / 2), 70, 110);
        var fundoNaJanela = 40 * (1 - Math.Exp(-2)) / 0.05;
        var massas = AmostraPorQuantis(Densidade, PicoZ.Inicio, PicoZ.Fim, (int)Math.Round(picoNaJanela + fundoNaJanela));
        var z = PicoZ.Ajustar(massas);

        Assert.Equal(91.188, z.Massa.Valor, 0.02);
        Assert.Equal(2.4955, z.LarguraNatural.Valor, 0.15);
        Assert.Equal(1.2, z.Resolucao.Valor, 0.15);
        Assert.InRange(z.Eventos, 4900, 5100);
        Assert.Equal(20, z.P[4], 2.0);
        Assert.Equal(0.05, z.P[5], 0.01);
        Assert.True(z.Ajuste.Qui2Reduzido < 0.5, $"χ²/ν = {z.Ajuste.Qui2Reduzido}"); // sem ruído, bem abaixo de 1
    }
}
