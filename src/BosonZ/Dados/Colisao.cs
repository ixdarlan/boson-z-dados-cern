namespace BosonZ.Dados;

/// <summary>Um múon: energia e momento em GeV (com c = 1) e carga elétrica (+1 ou −1).</summary>
public readonly record struct Muon(double E, double Px, double Py, double Pz, int Q);

/// <summary>Uma colisão com dois múons, como no CSV do CERN Open Data.</summary>
/// <param name="Run">Número da tomada de dados.</param>
/// <param name="Evento">Número do evento dentro da tomada.</param>
/// <param name="Muon1">O primeiro múon.</param>
/// <param name="Muon2">O segundo múon.</param>
/// <param name="MassaCern">A massa invariante já calculada pelo CERN (coluna M), em GeV.</param>
public sealed record Colisao(long Run, long Evento, Muon Muon1, Muon Muon2, double MassaCern);
