namespace BosonZ.Fisica;

/// <summary>Bordas de intervalos e contagens, com as mesmas regras do NumPy.</summary>
public static class Histograma
{
    /// <summary>
    /// <paramref name="n"/> números igualmente espaçados de <paramref name="inicio"/> a <paramref name="fim"/>,
    /// calculados como o <c>np.linspace</c>: inicio + i·passo, com o último igual a <paramref name="fim"/>.
    /// </summary>
    public static double[] Linspace(double inicio, double fim, int n)
    {
        var passo = (fim - inicio) / (n - 1);
        var valores = new double[n];
        for (var i = 0; i < n; i++)
        {
            valores[i] = (i * passo) + inicio;
        }

        valores[^1] = fim;
        return valores;
    }

    /// <summary>Espaçamento logarítmico, como o <c>np.logspace(log10(inicio), log10(fim), n)</c>.</summary>
    public static double[] Logspace(double inicio, double fim, int n) =>
        Linspace(Math.Log10(inicio), Math.Log10(fim), n).Select(e => Math.Pow(10, e)).ToArray();

    /// <summary>
    /// Contagem em cada intervalo [bordas[i], bordas[i+1]), com o último intervalo fechado à direita,
    /// como o <c>np.histogram</c>. Valores fora das bordas são ignorados.
    /// </summary>
    public static int[] Contar(IEnumerable<double> valores, IReadOnlyList<double> bordas)
    {
        var contagem = new int[bordas.Count - 1];
        var primeira = bordas[0];
        var ultima = bordas[^1];
        foreach (var v in valores)
        {
            if (v < primeira || v > ultima || double.IsNaN(v))
            {
                continue;
            }

            if (v == ultima)
            {
                contagem[^1]++;
                continue;
            }

            // maior i com bordas[i] <= v
            int baixo = 0, alto = bordas.Count - 1;
            while (alto - baixo > 1)
            {
                var meio = (baixo + alto) / 2;
                if (bordas[meio] <= v)
                {
                    baixo = meio;
                }
                else
                {
                    alto = meio;
                }
            }

            contagem[baixo]++;
        }

        return contagem;
    }

    /// <summary>Centro aritmético de cada intervalo.</summary>
    public static double[] Centros(IReadOnlyList<double> bordas) =>
        Enumerable.Range(0, bordas.Count - 1).Select(i => (bordas[i] + bordas[i + 1]) / 2).ToArray();

    /// <summary>Centro geométrico de cada intervalo (para escala logarítmica).</summary>
    public static double[] CentrosGeometricos(IReadOnlyList<double> bordas) =>
        Enumerable.Range(0, bordas.Count - 1).Select(i => Math.Sqrt(bordas[i] * bordas[i + 1])).ToArray();

    /// <summary>Erro de Poisson de cada contagem, √n, usando 1 para intervalos vazios (como na versão em Python).</summary>
    public static double[] ErrosDePoisson(IEnumerable<int> contagem) =>
        contagem.Select(n => Math.Sqrt(Math.Max(n, 1))).ToArray();
}
