using System.Net;
using System.Text;
using BosonZ.Dados;
using static BosonZ.Formatacao.NumeroBr;

namespace BosonZ.Testes;

public class DadosTestes
{
    private const string Exemplo = """
        Run,Event,type1,E1,px1,py1,pz1,pt1,eta1,phi1,Q1,type2,E2,px2,py2,pz2,pt2,eta2,phi2,Q2,M
        165617,74601703,G,9.6987,-9.5104,0.3662,1.8633,9.5175,0.1945,3.1031,-1,G,9.7633,7.3277,-1.1524,6.3473,7.4178,0.7756,-0.1560,1,17.4922

        """;

    [Fact]
    public void LeitorPegaAsColunasPeloNome()
    {
        var c = Assert.Single(LeitorCsv.Ler(Exemplo));
        Assert.Equal(165617, c.Run);
        Assert.Equal(74601703, c.Evento);
        Assert.Equal(new Muon(9.6987, -9.5104, 0.3662, 1.8633, -1), c.Muon1);
        Assert.Equal(new Muon(9.7633, 7.3277, -1.1524, 6.3473, 1), c.Muon2);
        Assert.Equal(17.4922, c.MassaCern);
        // a massa calculada aqui bate com a do CERN
        Assert.Equal(17.4922, Fisica.MassaInvariante.Calcular(c), 0.01);
    }

    [Fact]
    public void LeitorRecusaCsvSemColuna() =>
        Assert.Throws<FormatException>(() => LeitorCsv.Ler("Run,Event,E1\n1,2,3\n"));

    [Fact]
    public void HashDeGzNaoDependeDaCompressao()
    {
        var conteudo = Encoding.UTF8.GetBytes(Exemplo + string.Concat(Enumerable.Repeat("1,2,3\n", 1000)));
        var pasta = Directory.CreateTempSubdirectory().FullName;
        var forte = Path.Combine(pasta, "a.csv.gz");
        var fraco = Path.Combine(pasta, "b.csv.gz");
        File.WriteAllBytes(forte, Manifesto.Comprimir(conteudo));
        using (var arquivo = File.Create(fraco))
        using (var gz = new System.IO.Compression.GZipStream(arquivo, System.IO.Compression.CompressionLevel.Fastest))
        {
            gz.Write(conteudo);
        }

        Assert.Equal(Manifesto.Sha256(conteudo), Manifesto.HashDoArquivo(forte));
        Assert.Equal(Manifesto.Sha256(conteudo), Manifesto.HashDoArquivo(fraco));
    }

    [Fact]
    public void ManifestoGuardaAOrigemDosDados()
    {
        var info = Manifesto.Arquivos(Manifesto.Ler())[DadosCern.Arquivo]!;
        Assert.Equal(DadosCern.Url, info["url"]!.GetValue<string>());
        Assert.Equal(100_000, info["linhas"]!.GetValue<int>());
        Assert.Equal(64, info["sha256"]!.GetValue<string>().Length);
    }

    [Fact]
    public void ArquivosDeDadosBatemComOManifesto() => Assert.Empty(Manifesto.Verificar());

    [Fact]
    public void Adler32DoExemploDaWikipedia() =>
        Assert.Equal("adler32:11e60398", DadosCern.Adler32("Wikipedia"u8));

    [Fact]
    public void CopiaCongeladaEOArquivoPublicadoPeloCern()
    {
        // a soma de verificação do CSV descomprimido é a mesma que o portal publica para Dimuon_DoubleMu.csv
        var conteudo = Manifesto.Descomprimir(File.ReadAllBytes(Path.Combine(Caminhos.Dados, DadosCern.Arquivo)));
        Assert.Equal(DadosCern.ChecksumCern, DadosCern.Adler32(conteudo));
        Assert.Equal(13_935_840, conteudo.Length);
    }

    [Fact]
    public void VerificarApontaArquivoAlterado()
    {
        var pasta = Directory.CreateTempSubdirectory().FullName;
        File.Copy(Path.Combine(Caminhos.Dados, "manifesto.json"), Path.Combine(pasta, "manifesto.json"));
        File.WriteAllBytes(Path.Combine(pasta, DadosCern.Arquivo), Manifesto.Comprimir("Run,Event\n"u8.ToArray()));
        var problema = Assert.Single(Manifesto.Verificar(pasta));
        Assert.Contains("não bate", problema);
    }

    [Fact]
    public async Task BaixarTentaDeNovoQuandoOServidorFalha()
    {
        var agentes = new List<string>();
        var servidor = new ServidorFalso(n =>
        {
            if (n < 3)
            {
                throw new HttpRequestException("fora do ar");
            }

            return new HttpResponseMessage(HttpStatusCode.OK) { Content = new ByteArrayContent("ok"u8.ToArray()) };
        }, agentes);
        using var cliente = new HttpClient(servidor);
        cliente.DefaultRequestHeaders.UserAgent.ParseAdd(DadosCern.Agente);

        var resposta = await DadosCern.BaixarAsync(cliente, "https://exemplo.invalid", espera: TimeSpan.Zero);
        Assert.Equal("ok"u8.ToArray(), resposta);
        Assert.Equal(3, servidor.Chamadas);
        Assert.Equal(DadosCern.Agente, agentes[0]);
    }

    [Fact]
    public async Task BaixarNaoInsisteEmPedidoRecusado()
    {
        var servidor = new ServidorFalso(_ => new HttpResponseMessage(HttpStatusCode.NotFound));
        using var cliente = new HttpClient(servidor);
        var erro = await Assert.ThrowsAsync<InvalidOperationException>(
            () => DadosCern.BaixarAsync(cliente, "https://exemplo.invalid", espera: TimeSpan.Zero));
        Assert.Contains("recusou", erro.Message);
        Assert.Equal(1, servidor.Chamadas);
    }

    [Fact]
    public async Task ComandoVerificar()
    {
        var saida = new StringWriter();
        Assert.Equal(0, await Comandos.Executar(["verificar"], saida));
        Assert.Contains("conferido", saida.ToString());
    }

    [Fact]
    public async Task ComandoDesconhecidoMostraAAjuda()
    {
        var saida = new StringWriter();
        Assert.Equal(2, await Comandos.Executar(["xyz"], saida));
        Assert.Contains("Uso: boson-z", saida.ToString());
    }

    [Theory]
    [InlineData(100000, 0, "100.000")]
    [InlineData(90.7512, 2, "90,75")]
    [InlineData(-0.1234, 2, "−0,12")]
    [InlineData(-0.001, 2, "0,00")]
    [InlineData(2.5, 0, "2")] // metade arredonda para o par, como no Python
    public void NumeroBrasileiro(double valor, int casas, string esperado) => Assert.Equal(esperado, Br(valor, casas));

    [Theory]
    [InlineData(10000, "10.000")]
    [InlineData(1, "1")]
    [InlineData(0.5, "0,5")]
    public void RotuloDeEixo(double valor, string esperado) => Assert.Equal(esperado, Automatico(valor));

    private sealed class ServidorFalso(Func<int, HttpResponseMessage> responder, List<string>? agentes = null)
        : HttpMessageHandler
    {
        public int Chamadas { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage pedido, CancellationToken cancelar)
        {
            agentes?.Add(pedido.Headers.UserAgent.ToString());
            return Task.FromResult(responder(++Chamadas));
        }
    }
}
