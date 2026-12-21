using Microsoft.AspNetCore.Mvc;
using GestaoEspacosDesportivos.Dominio.Espacos;
using GestaoEspacosDesportivos.Servicos;
using GestaoEspacosDesportivos.Excecoes;

namespace GestaoEspacosDesportivos.Controllers;

/// <summary>
/// Controlador REST responsável pela consulta e gestão (CRUD) de espaços desportivos e respetivos equipamentos.
/// Operações de escrita exigem perfil de Administrador.
/// </summary>
[ApiController]
[Route("api/[controller]")]
public class EspacosController : ControllerBase
{
    private readonly GestorEspacos gestorEspacos;
    private readonly SessaoAutenticacao sessao;

    /// <summary>
    /// Inicializa o controlador de espaços com os serviços de catálogo e sessão.
    /// </summary>
    public EspacosController(GestorEspacos gestorEspacos, SessaoAutenticacao sessao)
    {
        this.gestorEspacos = gestorEspacos ?? throw new ArgumentNullException(nameof(gestorEspacos));
        this.sessao = sessao ?? throw new ArgumentNullException(nameof(sessao));
    }

    /// <summary>
    /// Lista os espaços desportivos disponíveis no catálogo, com filtragem opcional por tipo e estado.
    /// </summary>
    /// <param name="tipo">Filtro opcional pela subclasse de recinto (CampoFutebol, CourtTenis, Pavilhao, SalaFitness).</param>
    /// <param name="estado">Filtro opcional pelo estado operacional.</param>
    [HttpGet]
    public IActionResult Listar([FromQuery] TipoEspaco? tipo = null, [FromQuery] EstadoEspaco? estado = null)
    {
        List<EspacoDesportivo> lista = gestorEspacos.ListarEspacos(tipo, estado);
        return Ok(lista.Select(e => new
        {
            id = e.Id,
            nome = e.Nome,
            tipo = e.Tipo.ToString(),
            localizacao = e.Localizacao,
            capacidadeMaxima = e.CapacidadeMaxima,
            precoHora = e.PrecoHora,
            estado = e.Estado.ToString(),
            descricaoTecnica = e.ObterDescricaoTecnica(),
            equipamentos = e.Equipamentos.Select(eq => new
            {
                id = eq.Id,
                nome = eq.Nome,
                quantidadeDisponivel = eq.QuantidadeDisponivel,
                estado = eq.Estado.ToString()
            }).ToList()
        }));
    }

    /// <summary>
    /// Obtém os detalhes técnicos e lista de equipamentos de um espaço específico.
    /// </summary>
    /// <param name="id">Identificador único do espaço desportivo.</param>
    [HttpGet("{id}")]
    public IActionResult Detalhe(string id)
    {
        try
        {
            EspacoDesportivo espaco = gestorEspacos.ObterPorId(id);
            return Ok(new
            {
                id = espaco.Id,
                nome = espaco.Nome,
                tipo = espaco.Tipo.ToString(),
                localizacao = espaco.Localizacao,
                capacidadeMaxima = espaco.CapacidadeMaxima,
                precoHora = espaco.PrecoHora,
                estado = espaco.Estado.ToString(),
                descricaoTecnica = espaco.ObterDescricaoTecnica(),
                equipamentos = espaco.Equipamentos.Select(eq => new
                {
                    id = eq.Id,
                    nome = eq.Nome,
                    quantidadeDisponivel = eq.QuantidadeDisponivel,
                    estado = eq.Estado.ToString()
                }).ToList()
            });
        }
        catch (EspacoInexistenteException ex)
        {
            return NotFound(new { sucesso = false, mensagem = ex.Message });
        }
    }

    /// <summary>
    /// Cria um novo recinto desportivo instanciando polimorficamente a subclasse adequada ao tipo escolhido.
    /// Acesso exclusivo a Administradores.
    /// </summary>
    /// <param name="dados">Dados do novo recinto enviados no corpo JSON do pedido.</param>
    [HttpPost]
    public IActionResult Adicionar([FromBody] CriarEspacoDto dados)
    {
        try
        {
            sessao.ExigirAdministrador();

            if (dados == null)
            {
                return BadRequest(new { sucesso = false, mensagem = "Dados do recinto inválidos." });
            }

            string novoId = $"ESP-{DateTime.Now.Ticks % 100000:D5}";
            EspacoDesportivo novoEspaco;

            // Instanciação polimórfica de acordo com o tipo de recinto selecionado no formulário
            switch (dados.Tipo.ToLowerInvariant())
            {
                case "campofutebol":
                case "futebol":
                    novoEspaco = new CampoFutebol(
                        novoId,
                        dados.Nome,
                        dados.Localizacao,
                        dados.CapacidadeMaxima > 0 ? dados.CapacidadeMaxima : 22,
                        dados.PrecoHora,
                        dados.InfoEspecifica ?? "Sintético 4G",
                        dados.FlagBooleana ?? true
                    );
                    break;

                case "courttenis":
                case "tenis":
                    novoEspaco = new CourtTenis(
                        novoId,
                        dados.Nome,
                        dados.Localizacao,
                        dados.CapacidadeMaxima > 0 ? dados.CapacidadeMaxima : 4,
                        dados.PrecoHora,
                        dados.InfoEspecifica ?? "Terra Batida",
                        dados.FlagBooleana ?? false
                    );
                    break;

                case "pavilhao":
                    novoEspaco = new Pavilhao(
                        novoId,
                        dados.Nome,
                        dados.Localizacao,
                        dados.CapacidadeMaxima > 0 ? dados.CapacidadeMaxima : 100,
                        dados.PrecoHora,
                        dados.InfoEspecifica ?? "Piso de Madeira Flutuante"
                    );
                    break;

                case "salafitness":
                case "fitness":
                default:
                    novoEspaco = new SalaFitness(
                        novoId,
                        dados.Nome,
                        dados.Localizacao,
                        dados.CapacidadeMaxima > 0 ? dados.CapacidadeMaxima : 25,
                        dados.PrecoHora,
                        dados.FlagBooleana ?? true,
                        true
                    );
                    break;
            }

            gestorEspacos.AdicionarEspaco(novoEspaco);

            return CreatedAtAction(nameof(Detalhe), new { id = novoEspaco.Id }, new
            {
                sucesso = true,
                mensagem = "Recinto criado com sucesso.",
                id = novoEspaco.Id
            });
        }
        catch (AcessoNaoAutorizadoException ex)
        {
            return StatusCode(403, new { sucesso = false, mensagem = ex.Message });
        }
        catch (DadosInvalidosException ex)
        {
            return BadRequest(new { sucesso = false, mensagem = ex.Message });
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { sucesso = false, mensagem = $"Erro interno: {ex.Message}" });
        }
    }

    /// <summary>
    /// Atualiza os atributos editáveis (nome, localização, preço/hora ou estado) de um recinto existente.
    /// Acesso exclusivo a Administradores.
    /// </summary>
    [HttpPut("{id}")]
    public IActionResult Alterar(string id, [FromBody] AlterarEspacoDto dados)
    {
        try
        {
            sessao.ExigirAdministrador();

            EspacoDesportivo espaco = gestorEspacos.ObterPorId(id);
            if (!string.IsNullOrWhiteSpace(dados.Nome)) espaco.Nome = dados.Nome;
            if (!string.IsNullOrWhiteSpace(dados.Localizacao)) espaco.Localizacao = dados.Localizacao;
            if (dados.PrecoHora > 0) espaco.PrecoHora = dados.PrecoHora;
            if (dados.Estado.HasValue) espaco.Estado = dados.Estado.Value;

            gestorEspacos.AtualizarEspaco(espaco);
            return Ok(new { sucesso = true, mensagem = "Recinto atualizado com sucesso." });
        }
        catch (AcessoNaoAutorizadoException ex)
        {
            return StatusCode(403, new { sucesso = false, mensagem = ex.Message });
        }
        catch (EspacoInexistenteException ex)
        {
            return NotFound(new { sucesso = false, mensagem = ex.Message });
        }
    }

    /// <summary>
    /// Remove um recinto desportivo do catálogo pelo seu identificador.
    /// Acesso exclusivo a Administradores.
    /// </summary>
    [HttpDelete("{id}")]
    public IActionResult Remover(string id)
    {
        try
        {
            sessao.ExigirAdministrador();
            gestorEspacos.RemoverEspaco(id);
            return Ok(new { sucesso = true, mensagem = "Recinto removido com sucesso." });
        }
        catch (AcessoNaoAutorizadoException ex)
        {
            return StatusCode(403, new { sucesso = false, mensagem = ex.Message });
        }
        catch (EspacoInexistenteException ex)
        {
            return NotFound(new { sucesso = false, mensagem = ex.Message });
        }
    }
}

/// <summary>
/// Objeto de transferência de dados (DTO) para criação de um novo recinto desportivo.
/// </summary>
public class CriarEspacoDto
{
    public string Nome { get; set; } = string.Empty;
    public string Tipo { get; set; } = "CampoFutebol";
    public string Localizacao { get; set; } = string.Empty;
    public int CapacidadeMaxima { get; set; }
    public double PrecoHora { get; set; }
    public string? InfoEspecifica { get; set; }
    public bool? FlagBooleana { get; set; }
}

/// <summary>
/// Objeto de transferência de dados (DTO) para atualização parcial de um recinto existente.
/// </summary>
public class AlterarEspacoDto
{
    public string? Nome { get; set; }
    public string? Localizacao { get; set; }
    public double PrecoHora { get; set; }
    public EstadoEspaco? Estado { get; set; }
}
