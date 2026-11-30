namespace BosonZ.Fisica;

/// <summary>Resultado de um ajuste por mínimos quadrados ponderados.</summary>
/// <param name="Parametros">Os parâmetros do melhor ajuste.</param>
/// <param name="Covariancia">Matriz de covariância dos parâmetros.</param>
/// <param name="Qui2">χ² = Σ ((y − f(x)) / σ)².</param>
/// <param name="GrausDeLiberdade">Número de pontos menos número de parâmetros.</param>
/// <param name="Iteracoes">Iterações do Levenberg-Marquardt até convergir.</param>
public sealed record AjusteNaoLinear(
    double[] Parametros,
    double[,] Covariancia,
    double Qui2,
    int GrausDeLiberdade,
    int Iteracoes)
{
    /// <summary>Incerteza (um desvio padrão) de cada parâmetro: a raiz da diagonal da covariância.</summary>
    public double[] Erros => Enumerable.Range(0, Parametros.Length).Select(i => Math.Sqrt(Covariancia[i, i])).ToArray();

    /// <summary>χ² por grau de liberdade (perto de 1 quando a curva descreve bem os dados).</summary>
    public double Qui2Reduzido => Qui2 / GrausDeLiberdade;
}

/// <summary>
/// Mínimos quadrados não lineares ponderados por Levenberg-Marquardt, com limites simples nos
/// parâmetros e derivadas numéricas (diferenças centrais).
/// </summary>
/// <remarks>
/// Faz o papel do <c>scipy.optimize.curve_fit(f, x, y, sigma=erros, absolute_sigma=True)</c> da
/// versão em Python: minimiza χ² = Σ ((y − f(x)) / σ)² e a covariância é (JᵀWJ)⁻¹, com W = 1/σ²,
/// sem reescalar pelo χ² (os erros são tratados como absolutos, que é o caso de contagens de Poisson).
/// Quando o mínimo fica dentro dos limites, o resultado é o mesmo do método TRF que o SciPy usa
/// com limites.
/// </remarks>
public static class MinimosQuadrados
{
    public static AjusteNaoLinear Ajustar(
        IReadOnlyList<double> x,
        IReadOnlyList<double> y,
        IReadOnlyList<double> erros,
        Func<double, double[], double> modelo,
        double[] chute,
        double[]? inferior = null,
        double[]? superior = null,
        int maximoIteracoes = 2000)
    {
        var m = x.Count;
        var n = chute.Length;
        if (m <= n)
        {
            throw new ArgumentException("São precisos mais pontos do que parâmetros.", nameof(x));
        }

        if (y.Count != m || erros.Count != m)
        {
            throw new ArgumentException("x, y e erros precisam ter o mesmo tamanho.", nameof(y));
        }

        var parametros = Limitar((double[])chute.Clone(), inferior, superior);
        var custo = Qui2(parametros);
        var lambda = 1e-3;
        var iteracoes = 0;

        for (; iteracoes < maximoIteracoes; iteracoes++)
        {
            var (jtj, jtr) = Normais(parametros);
            var sistema = new double[n, n];
            for (var i = 0; i < n; i++)
            {
                for (var j = 0; j < n; j++)
                {
                    sistema[i, j] = jtj[i, j];
                }

                sistema[i, i] += lambda * Math.Max(jtj[i, i], 1e-300);
            }

            var passo = Resolver(sistema, jtr);
            var candidato = Limitar(parametros.Zip(passo, (p, d) => p + d).ToArray(), inferior, superior);
            var custoNovo = Qui2(candidato);

            if (custoNovo < custo)
            {
                var melhora = custo - custoNovo;
                var mudanca = candidato.Zip(parametros, (a, b) => Math.Abs(a - b) / (Math.Abs(b) + 1e-12)).Max();
                parametros = candidato;
                custo = custoNovo;
                lambda = Math.Max(lambda / 10, 1e-15);
                if (melhora <= 1e-14 * custo || mudanca < 1e-13)
                {
                    break;
                }
            }
            else
            {
                lambda *= 10;
                if (lambda > 1e15)
                {
                    break;
                }
            }
        }

        var (jtjFinal, _) = Normais(parametros);
        return new AjusteNaoLinear(parametros, Inverter(jtjFinal), custo, m - n, iteracoes);

        double Qui2(double[] p)
        {
            var soma = 0.0;
            for (var i = 0; i < m; i++)
            {
                var r = (y[i] - modelo(x[i], p)) / erros[i];
                soma += r * r;
            }

            return soma;
        }

        // JᵀWJ e JᵀW·r, com J das derivadas do modelo em relação aos parâmetros
        (double[,] JtJ, double[] JtR) Normais(double[] p)
        {
            var jtj = new double[n, n];
            var jtr = new double[n];
            var g = new double[n];
            for (var i = 0; i < m; i++)
            {
                Derivadas(x[i], p, g);
                var peso = 1 / (erros[i] * erros[i]);
                var r = y[i] - modelo(x[i], p);
                for (var a = 0; a < n; a++)
                {
                    jtr[a] += g[a] * r * peso;
                    for (var b = 0; b < n; b++)
                    {
                        jtj[a, b] += g[a] * g[b] * peso;
                    }
                }
            }

            return (jtj, jtr);
        }

        void Derivadas(double xi, double[] p, double[] g)
        {
            var q = (double[])p.Clone();
            for (var j = 0; j < n; j++)
            {
                var h = 1e-6 * Math.Max(Math.Abs(p[j]), 1e-3);
                q[j] = p[j] + h;
                var mais = modelo(xi, q);
                q[j] = p[j] - h;
                var menos = modelo(xi, q);
                q[j] = p[j];
                g[j] = (mais - menos) / (2 * h);
            }
        }
    }

    private static double[] Limitar(double[] p, double[]? inferior, double[]? superior)
    {
        for (var i = 0; i < p.Length; i++)
        {
            if (inferior is not null)
            {
                p[i] = Math.Max(p[i], inferior[i]);
            }

            if (superior is not null)
            {
                p[i] = Math.Min(p[i], superior[i]);
            }
        }

        return p;
    }

    /// <summary>Resolve A·x = b por eliminação de Gauss com pivoteamento parcial.</summary>
    internal static double[] Resolver(double[,] a, double[] b)
    {
        var n = b.Length;
        var m = (double[,])a.Clone();
        var x = (double[])b.Clone();
        for (var col = 0; col < n; col++)
        {
            var pivo = col;
            for (var lin = col + 1; lin < n; lin++)
            {
                if (Math.Abs(m[lin, col]) > Math.Abs(m[pivo, col]))
                {
                    pivo = lin;
                }
            }

            if (pivo != col)
            {
                for (var k = 0; k < n; k++)
                {
                    (m[col, k], m[pivo, k]) = (m[pivo, k], m[col, k]);
                }

                (x[col], x[pivo]) = (x[pivo], x[col]);
            }

            for (var lin = col + 1; lin < n; lin++)
            {
                var fator = m[lin, col] / m[col, col];
                for (var k = col; k < n; k++)
                {
                    m[lin, k] -= fator * m[col, k];
                }

                x[lin] -= fator * x[col];
            }
        }

        for (var lin = n - 1; lin >= 0; lin--)
        {
            var soma = x[lin];
            for (var k = lin + 1; k < n; k++)
            {
                soma -= m[lin, k] * x[k];
            }

            x[lin] = soma / m[lin, lin];
        }

        return x;
    }

    internal static double[,] Inverter(double[,] a)
    {
        var n = a.GetLength(0);
        var inversa = new double[n, n];
        for (var col = 0; col < n; col++)
        {
            var unitario = new double[n];
            unitario[col] = 1;
            var coluna = Resolver(a, unitario);
            for (var lin = 0; lin < n; lin++)
            {
                inversa[lin, col] = coluna[lin];
            }
        }

        return inversa;
    }
}
