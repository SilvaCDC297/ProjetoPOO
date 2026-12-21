namespace GestaoEspacosDesportivos.Dominio.Espacos;

/// <summary>
/// Categorias de recintos desportivos suportadas pelo sistema.
/// </summary>
public enum TipoEspaco
{
    CampoFutebol,
    CourtTenis,
    Pavilhao,
    SalaFitness
}

/// <summary>
/// Estado operacional de disponibilidade de um espaço desportivo.
/// </summary>
public enum EstadoEspaco
{
    Disponivel,
    Indisponivel
}

/// <summary>
/// Estado de conservação de um equipamento associado a um recinto.
/// </summary>
public enum EstadoEquipamento
{
    Novo,
    Bom,
    Desgastado,
    EmManutencao
}
