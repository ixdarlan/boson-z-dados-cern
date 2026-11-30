# Descobrindo o bóson Z com dados abertos do CERN

[![CI](https://github.com/ixdarlan/boson-z-dados-cern/actions/workflows/ci.yml/badge.svg)](https://github.com/ixdarlan/boson-z-dados-cern/actions/workflows/ci.yml)
![.NET 10](https://img.shields.io/badge/.NET-10%20LTS-512bd4)
[![Código: MIT](https://img.shields.io/badge/c%C3%B3digo-MIT-blue)](LICENSE)
[![Texto e figuras: CC BY 4.0](https://img.shields.io/badge/texto%20e%20figuras-CC%20BY%204.0-lightgrey)](LICENSE-CONTEUDO.md)

100 mil colisões do LHC, uma fórmula da relatividade e um histograma bastam para reencontrar o bóson Z, uma partícula que vive 2,6 × 10⁻²⁵ segundo.

<picture>
  <source media="(prefers-color-scheme: dark)" srcset="figuras/espectro-escuro.png">
  <img alt="Histograma da massa invariante de 100 mil pares de múons, com os picos das partículas ρ/ω, φ, J/ψ, ψ(2S), ϒ e Z" src="figuras/espectro-claro.png">
</picture>

## O que os dados mostram

- **Cada pico é uma partícula.** Sem nenhum filtro especial aparecem ρ/ω, φ, J/ψ, ψ(2S), a família ϒ e o bóson Z, partículas descobertas entre 1961 e 1983.
- **A massa do Z sai em 90,75 ± 0,04 GeV**, 0,5% abaixo do valor oficial (91,19 GeV). As do J/ψ e do ϒ(1S) ficam a 0,1% e 0,2%.
- **Separando o efeito do detector, sobra a largura natural do Z: 2,83 ± 0,25 GeV** (oficial: 2,50 GeV). Pelo princípio da incerteza, a largura oficial corresponde a uma vida de cerca de 2,6 × 10⁻²⁵ segundo.

<picture>
  <source media="(prefers-color-scheme: dark)" srcset="figuras/boson-z-escuro.png">
  <img alt="Pico do bóson Z entre 70 e 110 GeV, com o ajuste do perfil de Voigt sobre os dados" src="figuras/boson-z-claro.png">
</picture>

## Como foi feito

1. **Dados:** 100 mil colisões com dois múons registradas pelo detector CMS em 2011, do [CERN Open Data](https://opendata.cern.ch/record/545). A análise usa uma cópia congelada do arquivo (veja [Reprodutibilidade](#reprodutibilidade)).
2. **Massa invariante:** com a energia e o momento dos dois múons,

   ```math
   M = \sqrt{(E_1 + E_2)^2 - \lVert \vec p_1 + \vec p_2 \rVert^2}
   ```

   O resultado bate com a coluna `M` que o CERN já traz em 99,80% das colisões (diferença menor que 0,01 GeV).
3. **Ajustes:** gaussiana com fundo linear para o J/ψ e o ϒ(1S); perfil de Voigt (largura natural + resolução do detector) com fundo exponencial para o Z. Os ajustes são por mínimos quadrados ponderados pelo erro de Poisson de cada intervalo (Levenberg-Marquardt), e o perfil de Voigt é calculado pela função de Faddeeva, com a aproximação de Weideman (1994).

O código está em C# (.NET 10). [`src/BosonZ/Analise.cs`](src/BosonZ/Analise.cs) segue a mesma ordem do texto acima; os cálculos ficam em [`src/BosonZ/Fisica/`](src/BosonZ/Fisica).

| Resultado | Valor |
| --- | --- |
| Massa do J/ψ | 3,0931 ± 0,0004 GeV (oficial 3,0969; −0,12%) |
| Massa do ϒ(1S) | 9,443 ± 0,003 GeV (oficial 9,4604; −0,18%) |
| Massa do Z | 90,75 ± 0,04 GeV (oficial 91,1880; −0,48%) |
| Largura natural do Z (Γ) | 2,83 ± 0,25 GeV |
| Resolução do CMS no Z (σ) | 1,17 ± 0,13 GeV |
| Colisões com Z | 5.351 das 5.716 entre 70 e 110 GeV |
| χ² por grau de liberdade do ajuste do Z | 1,64 |

## Rodar no seu computador

É preciso o [SDK do .NET 10](https://dotnet.microsoft.com/download/dotnet/10.0). Da raiz do repositório:

```bash
dotnet run --project src/BosonZ.Cli -- tudo
```

| Comando | O que faz |
| --- | --- |
| `verificar` | confere os arquivos de `dados/` com o manifesto |
| `analisar` | mostra todos os resultados: as tabelas e os números deste README |
| `figuras` | desenha as duas figuras em `figuras/`, nos temas claro e escuro |
| `tudo` | `analisar` + `figuras` |
| `atualizar` | baixa o arquivo de novo do CERN Open Data (14 MB) e regrava a cópia congelada |

Testes: `dotnet test`. Eles conferem a massa invariante, o perfil de Voigt e os ajustes com dados sintéticos de resposta conhecida e recalculam cada número deste README a partir da cópia congelada.

A primeira versão da análise foi um notebook em Python (Jupyter). Ela está na tag [`v1-python`](https://github.com/ixdarlan/boson-z-dados-cern/tree/v1-python), e a versão em C# chega aos mesmos números.

## Reprodutibilidade

- **Dados congelados.** O CSV do CERN está em `dados/` (6 MB comprimido), e [`dados/manifesto.json`](dados/manifesto.json) guarda a URL, a data do download, o hash SHA-256 e a soma de verificação que o próprio portal publica (adler32). Toda leitura confere o hash e avisa se algo mudou.
- **Versões travadas.** O SDK está fixado em [`global.json`](global.json), e as versões dos pacotes em [`Directory.Packages.props`](Directory.Packages.props) e nos `packages.lock.json`.
- **Mesma aparência em qualquer máquina.** As figuras usam a fonte Inter, que vem no repositório (`fontes/`, licença OFL) e é desenhada com SkiaSharp.
- **Conferência automática.** A cada envio ao GitHub, o [CI](.github/workflows/ci.yml) confere os dados, roda os testes, refaz a análise e as figuras e verifica a formatação.

## Estrutura

```
dados/                  cópia congelada do CSV do CERN + manifesto com os hashes
figuras/                as figuras do README (claro e escuro)
fontes/                 Inter (OFL)
src/BosonZ/             biblioteca: dados, física (massa, histogramas, Voigt, ajustes), figuras, relatório
src/BosonZ.Cli/         linha de comando (verificar, analisar, figuras, tudo, atualizar)
testes/BosonZ.Testes/   testes xUnit
```

## Limitações

A amostra foi preparada pelo CERN para educação e divulgação: traz só parte da informação de cada colisão e não serve para uma análise completa. Não foram feitas correções de eficiência, calibração de momento nem de radiação dos múons, e as incertezas mostradas são só estatísticas. Todas as massas saem um pouco abaixo das oficiais, o que sugere uma pequena calibração de momento que a amostra não traz; no Z, múons que perdem energia emitindo fótons puxam o pico para baixo e deixam os dados um pouco acima da curva entre 82 e 87 GeV.

## Como citar

Use o botão **Cite this repository** do GitHub (gerado a partir de [`CITATION.cff`](CITATION.cff)). As referências estão em BibTeX em [`referencias.bib`](referencias.bib).

## Licença

Código sob [MIT](LICENSE); texto e figuras sob [CC BY 4.0](LICENSE-CONTEUDO.md). Os dados do CERN Open Data estão sob CC0 (domínio público).

## Fontes

- McCauley, T. (2017). *Datasets derived from the Run2011A SingleElectron, SingleMu, DoubleElectron, and DoubleMu primary datasets*. CERN Open Data Portal, [registro 545](https://opendata.cern.ch/record/545). Licença CC0.
- Navas, S. et al. (Particle Data Group) (2024). *Review of Particle Physics*. Phys. Rev. D 110, 030001. [doi:10.1103/PhysRevD.110.030001](https://doi.org/10.1103/PhysRevD.110.030001)
- Weideman, J. A. C. (1994). *Computation of the complex error function*. SIAM J. Numer. Anal. 31(5), 1497–1518. [doi:10.1137/0731077](https://doi.org/10.1137/0731077)
