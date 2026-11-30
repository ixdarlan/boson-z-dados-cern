using System.Globalization;
using System.Net;
using System.Text;
using System.Text.Json.Nodes;

namespace BosonZ.Dados;

/// <summary>
/// Os dados da análise: 100 mil colisões com dois múons do CMS (2011), do CERN Open Data.
/// </summary>
/// <remarks>
/// A análise lê a cópia congelada em dados/, que está no Git, e cada leitura confere o hash do
/// manifesto. Assim os números saem iguais em qualquer máquina, mesmo que o portal mude o arquivo.
/// <see cref="AtualizarAsync"/> baixa tudo de novo e regrava a cópia e o manifesto.
/// </remarks>
public static class DadosCern
{
    public const string Url = "https://opendata.cern.ch/record/545/files/Dimuon_DoubleMu.csv";
    public const string Registro = "https://opendata.cern.ch/record/545";
    public const string Agente = "boson-z-dados-cern/2.0 (.NET HttpClient)";
    public const string Arquivo = "Dimuon_DoubleMu.csv.gz";

    public const string Fonte =
        "McCauley, T. (2017), CERN Open Data Portal, registro 545 (CMS, Run2011A, DoubleMu), CC0";

    /// <summary>Soma de verificação que o próprio portal publica para o arquivo (API do registro 545).</summary>
    public const string ChecksumCern = "adler32:5b87a72a";

    /// <summary>Adler-32 (RFC 1950), o algoritmo de soma de verificação que o CERN Open Data usa.</summary>
    public static string Adler32(ReadOnlySpan<byte> conteudo)
    {
        const uint modulo = 65521;
        uint a = 1, b = 0;
        foreach (var octeto in conteudo)
        {
            a = (a + octeto) % modulo;
            b = (b + a) % modulo;
        }

        return $"adler32:{(b << 16) | a:x8}";
    }

    /// <summary>As colisões, como estão na cópia congelada.</summary>
    public static IReadOnlyList<Colisao> Carregar() => LeitorCsv.LerArquivo(Conferir(Arquivo));

    private static string Conferir(string nome)
    {
        var caminho = Path.Combine(Caminhos.Dados, nome);
        if (!File.Exists(caminho))
        {
            throw new FileNotFoundException(
                $"{caminho} não existe. Rode `dotnet run --project src/BosonZ.Cli -- atualizar` para baixar os dados do CERN.");
        }

        var info = Manifesto.Arquivos(Manifesto.Ler())[nome];
        if (info is null)
        {
            Avisos.Emitir($"{nome} não está no manifesto; não dá para garantir que é a cópia original.");
        }
        else if (Manifesto.HashDoArquivo(caminho) != info["sha256"]!.GetValue<string>())
        {
            Avisos.Emitir($"{nome} mudou desde o manifesto: os números podem não bater com o README.");
        }

        return caminho;
    }

    // ---------- Download ----------

    public static HttpClient NovoCliente()
    {
        var cliente = new HttpClient { Timeout = TimeSpan.FromSeconds(300) };
        cliente.DefaultRequestHeaders.UserAgent.ParseAdd(Agente);
        return cliente;
    }

    /// <summary>Baixa uma URL, tentando de novo com espera crescente (5, 10, 20 s) se o servidor falhar.</summary>
    /// <remarks>Erros 4xx (pedido errado) não melhoram tentando de novo, exceto o 429 (muitos pedidos).</remarks>
    public static async Task<byte[]> BaixarAsync(HttpClient cliente, string url, int tentativas = 4,
        TimeSpan? espera = null, CancellationToken cancelar = default)
    {
        var intervalo = espera ?? TimeSpan.FromSeconds(5);
        for (var tentativa = 1; ; tentativa++)
        {
            try
            {
                using var resposta = await cliente.GetAsync(url, cancelar);
                var codigo = (int)resposta.StatusCode;
                if (codigo is >= 400 and < 500 && resposta.StatusCode != HttpStatusCode.TooManyRequests)
                {
                    throw new InvalidOperationException($"O servidor recusou o pedido ({codigo}): {url}");
                }

                resposta.EnsureSuccessStatusCode();
                return await resposta.Content.ReadAsByteArrayAsync(cancelar);
            }
            catch (Exception erro) when (erro is HttpRequestException or TaskCanceledException &&
                                         !cancelar.IsCancellationRequested)
            {
                if (tentativa >= tentativas)
                {
                    throw new InvalidOperationException(
                        $"Não foi possível baixar depois de {tentativas} tentativas: {url}", erro);
                }

                await Task.Delay(intervalo * Math.Pow(2, tentativa - 1), cancelar);
            }
        }
    }

    internal static int ContarLinhas(byte[] csv) =>
        Math.Max(0, Encoding.UTF8.GetString(csv).Split('\n').Count(l => l.Trim().Length > 0) - 1);

    /// <summary>Baixa o CSV de novo do CERN, regrava dados/ e o manifesto e devolve o manifesto novo.</summary>
    public static async Task<JsonObject> AtualizarAsync(TextWriter? saida = null, CancellationToken cancelar = default)
    {
        var anteriores = Manifesto.Arquivos(Manifesto.Ler());
        Directory.CreateDirectory(Caminhos.Bruto);
        var agora = DateTimeOffset.UtcNow.ToString("yyyy-MM-ddTHH:mm:ssZ", CultureInfo.InvariantCulture);

        using var cliente = NovoCliente();
        var conteudo = await BaixarAsync(cliente, Url, cancelar: cancelar);
        await File.WriteAllBytesAsync(Path.Combine(Caminhos.Bruto, "Dimuon_DoubleMu.csv"), conteudo, cancelar);
        await File.WriteAllBytesAsync(Path.Combine(Caminhos.Dados, Arquivo), Manifesto.Comprimir(conteudo), cancelar);

        var info = new JsonObject
        {
            ["fonte"] = Fonte,
            ["registro"] = Registro,
            ["url"] = Url,
            ["baixado_em"] = agora,
            ["linhas"] = ContarLinhas(conteudo),
            ["checksum_cern"] = Adler32(conteudo),
            ["sha256"] = Manifesto.Sha256(conteudo),
        };
        var manifesto = new JsonObject
        {
            ["descricao"] =
                "Cópia congelada dos dados usados na análise. O SHA-256 dos .gz é o do conteúdo descomprimido.",
            ["arquivos"] = new JsonObject { [Arquivo] = info },
        };
        Manifesto.Gravar(manifesto);
        saida?.WriteLine($"{Arquivo}: {ContarLinhas(conteudo)} colisões baixadas de {Url}");
        if (Adler32(conteudo) != ChecksumCern)
        {
            saida?.WriteLine($"Atenção: a soma de verificação ({Adler32(conteudo)}) não é a publicada pelo CERN " +
                             $"({ChecksumCern}). O download pode estar corrompido ou o arquivo mudou no portal.");
        }

        var antes = anteriores[Arquivo];
        if (antes is not null && antes["sha256"]!.GetValue<string>() != info["sha256"]!.GetValue<string>())
        {
            saida?.WriteLine($"Atenção: {Arquivo} mudou desde a última cópia; os números podem mudar.");
        }

        return manifesto;
    }
}

/// <summary>Avisos de integridade dos dados. Por padrão vão para a saída de erro.</summary>
public static class Avisos
{
    public static Action<string> Emitir { get; set; } = mensagem => Console.Error.WriteLine($"Aviso: {mensagem}");
}
