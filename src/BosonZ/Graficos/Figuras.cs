using BosonZ.Fisica;
using SkiaSharp;
using static BosonZ.Formatacao.NumeroBr;

namespace BosonZ.Graficos;

/// <summary>
/// As duas figuras da análise. Cada uma é desenhada nos dois temas e salva em
/// figuras/&lt;nome&gt;-claro.png e figuras/&lt;nome&gt;-escuro.png. As medidas (em pixels, a 160 dpi)
/// reproduzem as figuras originais, feitas em Matplotlib.
/// </summary>
public static class Figuras
{
    private const string FonteCern = "Dados: CERN Open Data, registro 545 (CMS, 2011), domínio público (CC0)";

    public static IReadOnlyList<string> DesenharTodas(Analise a, string? pasta = null)
    {
        pasta ??= Caminhos.Figuras;
        var salvas = new List<string>();
        foreach (var tema in Tema.Todos)
        {
            salvas.Add(Salvar(pasta, "espectro", Espectro(a, tema), tema));
            salvas.Add(Salvar(pasta, "boson-z", BosonZ(a, tema), tema));
        }

        return salvas;
    }

    private static string Salvar(string pasta, string nome, Figura figura, Tema tema)
    {
        using (figura)
        {
            var caminho = Path.Combine(pasta, $"{nome}-{tema.Nome}.png");
            figura.Salvar(caminho);
            return caminho;
        }
    }

    // ---------- 3. O espectro: cada pico é uma partícula ----------

    public static Figura Espectro(Analise a, Tema t)
    {
        var fig = new Figura(1536, 1025, t);
        var ax = new Eixos(fig, new SKRect(247.3f, 146.0f, 1487.8f, 836.2f), new Escala(0.3, 300, Log: true),
            new Escala(0.8, 15000, Log: true));
        double[] decadasX = [1, 10, 100];
        double[] decadasY = [1, 10, 100, 1000, 10000];
        ax.Grade(decadasX, decadasY);

        // intervalos vazios viram lacunas
        var comEventos = a.ContagemEspectro.Select(n => n > 0 ? n : double.NaN).ToArray();
        ax.Degraus(comEventos, Analise.BordasEspectro, t.Azul, 1.3);
        ax.Moldura();

        foreach (var pico in Analise.Picos)
        {
            ax.AnotarDeslocado(pico.Nome, (pico.Massa, a.AlturaDoPico(pico.Massa) * 1.12), pico.Deslocamento);
        }

        ax.MarcasX(decadasX.Select(v => (v, Automatico(v))));
        ax.MarcasY(decadasY.Select(v => (v, Automatico(v))));
        ax.NomeX("massa do par de múons (GeV)");
        ax.NomeY("colisões por intervalo de massa");
        ax.Titulo("Cada pico é uma partícula",
            $"Massa invariante de {Br(a.Colisoes.Count / 1000.0)} mil pares de múons registrados pelo CMS em 2011");
        fig.Fonte(FonteCern);
        return fig;
    }

    // ---------- 5. Zoom no bóson Z ----------

    public static Figura BosonZ(Analise a, Tema t)
    {
        var z = a.Z;
        var pico = z.Curva(z.Massa.Valor);
        var fig = new Figura(1409, 967, t);
        var ax = new Eixos(fig, new SKRect(227.5f, 146.0f, 1343.1f, 786.5f), new Escala(PicoZ.Inicio, PicoZ.Fim),
            new Escala(0, pico * 1.15));
        var marcasX = Enumerable.Range(0, 9).Select(i => PicoZ.Inicio + (5 * i)).ToArray();
        var marcasY = Enumerable.Range(0, 10).Select(i => 100.0 * i).Where(v => v <= pico * 1.15).ToArray();
        ax.Grade(marcasX, marcasY);

        var fino = Histograma.Linspace(PicoZ.Inicio, PicoZ.Fim, 600);
        ax.Linha(fino, fino.Select(z.SoFundo).ToArray(), t.Texto2, 1.5);
        ax.Linha(fino, fino.Select(z.Curva).ToArray(), t.Laranja);
        ax.Moldura();
        ax.BarrasDeErro(z.Janela.Centros, z.Janela.Contagem.Select(n => (double)n).ToArray(), z.Janela.Erros, t.Azul,
            4.5, t.Fundo, 1.2);

        ax.AnotarDeslocado($"pico em {Br(z.Massa.Valor, 2)} GeV", (z.Massa.Valor, pico * 1.02), (70, 6),
            Horizontal.Esquerda, Vertical.Centro);

        ax.MarcasX(marcasX.Select(v => (v, Automatico(v))));
        ax.MarcasY(marcasY.Select(v => (v, Automatico(v))));
        ax.NomeX("massa do par de múons (GeV)");
        ax.NomeY("colisões a cada 0,5 GeV");
        ax.Legenda(
        [
            new ItemLinha("só o fundo", t.Texto2, 1.5),
            new ItemLinha("ajuste: pico do Z + fundo", t.Laranja),
            new ItemBarraDeErro("dados", t.Azul, 4.5, t.Fundo, 1.2),
        ], new SKPoint(ax.Area.Left, ax.Area.Top), Ancora.SuperiorEsquerda);
        ax.Titulo("O bóson Z, medido",
            $"Ajuste do perfil de Voigt às {Br(z.Janela.Total)} colisões entre {Br(PicoZ.Inicio)} e {Br(PicoZ.Fim)} GeV");
        fig.Fonte(FonteCern);
        return fig;
    }
}
