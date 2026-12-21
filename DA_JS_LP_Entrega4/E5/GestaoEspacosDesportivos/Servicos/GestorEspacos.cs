using GestaoEspacosDesportivos.Dominio.Espacos;
using GestaoEspacosDesportivos.Excecoes;
using GestaoEspacosDesportivos.Persistencia;

namespace GestaoEspacosDesportivos.Servicos;

/// <summary>
/// Serviço responsável pela gestão de catálogo, CRUD e inventário dos recintos desportivos.
/// </summary>
public class GestorEspacos
{
    private readonly List<EspacoDesportivo> espacos;
    private readonly IPersistencia<EspacoDesportivo> persistencia;

    /// <summary>
    /// Inicializa o gestor de espaços carregando o catálogo existente a partir da persistência.
    /// </summary>
    /// <param name="persistencia">Repositório de persistência para entidades <see cref="EspacoDesportivo"/>.</param>
    public GestorEspacos(IPersistencia<EspacoDesportivo> persistencia)
    {
        this.persistencia = persistencia ?? throw new ArgumentNullException(nameof(persistencia));
        this.espacos = persistencia.Carregar();
    }

    /// <summary>
    /// Regista um novo recinto desportivo no catálogo garantindo unicidade do identificador.
    /// </summary>
    /// <param name="espaco">Instância concreta de <see cref="EspacoDesportivo"/> a adicionar.</param>
    public void AdicionarEspaco(EspacoDesportivo espaco)
    {
        ArgumentNullException.ThrowIfNull(espaco);

        if (espacos.Any(e => e.Id.Equals(espaco.Id, StringComparison.OrdinalIgnoreCase)))
            throw new DadosInvalidosException("Id", $"Já existe um espaço com o ID '{espaco.Id}'.");

        espacos.Add(espaco);
        persistencia.Guardar(espacos);
    }

    /// <summary>
    /// Atualiza os dados de um recinto existente e sincroniza a alteração em disco.
    /// </summary>
    /// <param name="espacoAtualizado">Instância modificada com identificador correspondente.</param>
    public void AtualizarEspaco(EspacoDesportivo espacoAtualizado)
    {
        ArgumentNullException.ThrowIfNull(espacoAtualizado);

        int index = espacos.FindIndex(e => e.Id.Equals(espacoAtualizado.Id, StringComparison.OrdinalIgnoreCase));
        if (index == -1)
            throw new EspacoInexistenteException(espacoAtualizado.Id);

        espacos[index] = espacoAtualizado;
        persistencia.Guardar(espacos);
    }

    /// <summary>
    /// Remove um espaço desportivo do catálogo através do seu identificador.
    /// </summary>
    /// <param name="id">Identificador único do recinto.</param>
    public void RemoverEspaco(string id)
    {
        EspacoDesportivo espaco = ObterPorId(id);
        espacos.Remove(espaco);
        persistencia.Guardar(espacos);
    }

    /// <summary>
    /// Procura um espaço desportivo pelo seu ID, lançando <see cref="EspacoInexistenteException"/> se não existir.
    /// </summary>
    /// <param name="id">Identificador único do recinto.</param>
    public EspacoDesportivo ObterPorId(string id)
    {
        if (string.IsNullOrWhiteSpace(id))
            throw new DadosInvalidosException("Id", "O identificador do espaço é obrigatório.");

        EspacoDesportivo? espaco = espacos.FirstOrDefault(e => e.Id.Equals(id, StringComparison.OrdinalIgnoreCase));
        if (espaco == null)
            throw new EspacoInexistenteException(id);

        return espaco;
    }

    /// <summary>
    /// Lista os recintos aplicando filtros opcionais por categoria e disponibilidade.
    /// </summary>
    /// <param name="tipo">Filtro opcional pela subclasse/tipo de recinto.</param>
    /// <param name="estado">Filtro opcional pelo estado operacional.</param>
    public List<EspacoDesportivo> ListarEspacos(TipoEspaco? tipo = null, EstadoEspaco? estado = null)
    {
        IEnumerable<EspacoDesportivo> query = espacos;

        if (tipo.HasValue)
            query = query.Where(e => e.Tipo == tipo.Value);

        if (estado.HasValue)
            query = query.Where(e => e.Estado == estado.Value);

        return query.ToList();
    }

    /// <summary>
    /// Devolve uma cópia defensiva de todos os recintos registados.
    /// </summary>
    public List<EspacoDesportivo> ListarTodos() => new(espacos);
}
