namespace BosonZ.Fisica;

/// <summary>Uma janela de massa transformada em histograma: bordas, centros, contagens e erros de Poisson.</summary>
public sealed record Janela(double Inicio, double Fim, double[] Bordas, double[] Centros, int[] Contagem, double[] Erros)
{
    /// <summary>Quantas massas caíram estritamente entre <see cref="Inicio"/> e <see cref="Fim"/>.</summary>
    public int Total => Contagem.Sum();

    public double LarguraDoIntervalo => Bordas[1] - Bordas[0];

    /// <summary>Seleciona as massas entre <paramref name="inicio"/> e <paramref name="fim"/> e conta em <paramref name="intervalos"/> intervalos iguais.</summary>
    public static Janela Criar(IEnumerable<double> massas, double inicio, double fim, int intervalos)
    {
        var bordas = Histograma.Linspace(inicio, fim, intervalos + 1);
        var contagem = Histograma.Contar(massas.Where(m => m > inicio && m < fim), bordas);
        return new Janela(inicio, fim, bordas, Histograma.Centros(bordas), contagem, Histograma.ErrosDePoisson(contagem));
    }
}

/// <summary>Massa de um pico medida por ajuste, com a incerteza estatística (um desvio padrão).</summary>
public sealed record MassaMedida(double Valor, double Erro);

/// <summary>
/// Ajuste de um pico estreito (J/ψ, ϒ): uma gaussiana mais uma reta para o fundo,
/// f(x) = A·exp(−½((x − M)/s)²) + a + b·x.
/// </summary>
public sealed class PicoGaussiano
{
    private PicoGaussiano(Janela janela, AjusteNaoLinear ajuste)
    {
        Janela = janela;
        Ajuste = ajuste;
    }

    public Janela Janela { get; }
    public AjusteNaoLinear Ajuste { get; }
    public MassaMedida Massa => new(Ajuste.Parametros[0], Ajuste.Erros[0]);
    public double Largura => Math.Abs(Ajuste.Parametros[1]);

    public static double Modelo(double x, double[] p) =>
        (p[2] * Math.Exp(-0.5 * Math.Pow((x - p[0]) / p[1], 2))) + p[3] + (p[4] * x);

    /// <summary>Ajusta o pico em 60 intervalos entre <paramref name="inicio"/> e <paramref name="fim"/>, partindo de <paramref name="chute"/>.</summary>
    public static PicoGaussiano Ajustar(IEnumerable<double> massas, double inicio, double fim, double chute)
    {
        var janela = Janela.Criar(massas, inicio, fim, 60);
        var ajuste = MinimosQuadrados.Ajustar(janela.Centros, janela.Contagem.Select(c => (double)c).ToArray(),
            janela.Erros, Modelo, [chute, 0.01 * chute, janela.Contagem.Max(), 1, 0]);
        return new PicoGaussiano(janela, ajuste);
    }
}

/// <summary>
/// Ajuste do pico do bóson Z: perfil de Voigt (largura natural Γ e resolução σ) mais um fundo que
/// cai exponencialmente, f(x) = N·Δ·V(x − M; σ, Γ/2) + a·exp(−k(x − x₀)), com Δ a largura do intervalo.
/// </summary>
public sealed class PicoZ
{
    public const double Inicio = 70;
    public const double Fim = 110;
    public const int Intervalos = 80; // 0,5 GeV cada

    private static readonly double[] Inferior = [85, 0.1, 0.1, 0, 0, 0];
    private static readonly double[] Superior = [95, 10, 10, 1e6, 1e4, 1];

    private PicoZ(Janela janela, AjusteNaoLinear ajuste)
    {
        Janela = janela;
        Ajuste = ajuste;
    }

    public Janela Janela { get; }
    public AjusteNaoLinear Ajuste { get; }
    public double[] P => Ajuste.Parametros;

    public MassaMedida Massa => new(P[0], Ajuste.Erros[0]);

    /// <summary>Largura natural Γ (largura total a meia altura da Breit-Wigner), em GeV.</summary>
    public MassaMedida LarguraNatural => new(P[1], Ajuste.Erros[1]);

    /// <summary>Resolução do detector σ, em GeV.</summary>
    public MassaMedida Resolucao => new(P[2], Ajuste.Erros[2]);

    /// <summary>Número de colisões atribuídas ao pico do Z.</summary>
    public double Eventos => P[3];

    public static double Fundo(double x, double a, double k) => a * Math.Exp(-k * (x - Inicio));

    public static double Modelo(double x, double[] p, double larguraDoIntervalo) =>
        (p[3] * larguraDoIntervalo * Voigt.Perfil(x - p[0], p[2], p[1] / 2)) + Fundo(x, p[4], p[5]);

    public double Curva(double x) => Modelo(x, P, Janela.LarguraDoIntervalo);

    public double SoFundo(double x) => Fundo(x, P[4], P[5]);

    public static PicoZ Ajustar(IEnumerable<double> massas)
    {
        var janela = Janela.Criar(massas, Inicio, Fim, Intervalos);
        var largura = janela.LarguraDoIntervalo;
        var ajuste = MinimosQuadrados.Ajustar(janela.Centros, janela.Contagem.Select(c => (double)c).ToArray(),
            janela.Erros, (x, p) => Modelo(x, p, largura), [91, 2.5, 1.5, janela.Total, 20, 0.05], Inferior, Superior);
        return new PicoZ(janela, ajuste);
    }
}
