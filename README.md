# Descobrindo o bóson Z com dados abertos do CERN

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

1. **Dados:** 100 mil colisões com dois múons registradas pelo detector CMS em 2011, do [CERN Open Data](https://opendata.cern.ch/record/545).
2. **Massa invariante:** com a energia e o momento dos dois múons,

   ```math
   M = \sqrt{(E_1 + E_2)^2 - \lVert \vec p_1 + \vec p_2 \rVert^2}
   ```

3. **Ajustes:** gaussiana com fundo para o J/ψ e o ϒ(1S); perfil de Voigt (largura natural + resolução do detector) com fundo exponencial para o Z.

O passo a passo, com as explicações, está em [`analise.ipynb`](analise.ipynb).

## Rodar no seu computador

```bash
pip install -r requirements.txt
jupyter lab analise.ipynb
```

Na primeira execução o notebook baixa os dados do CERN (cerca de 14 MB) para a pasta `dados/`.

## Limitações

A amostra foi preparada pelo CERN para educação e divulgação, sem todas as calibrações do detector, e as incertezas mostradas são só estatísticas. Mais detalhes no fim do notebook.

## Fontes

- McCauley, T. (2017). *Datasets derived from the Run2011A SingleElectron, SingleMu, DoubleElectron, and DoubleMu primary datasets*. CERN Open Data Portal. Licença CC0.
- Navas, S. et al. (Particle Data Group) (2024). *Review of Particle Physics*. Phys. Rev. D 110, 030001.
