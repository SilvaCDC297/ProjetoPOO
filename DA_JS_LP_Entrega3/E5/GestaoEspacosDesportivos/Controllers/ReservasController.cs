using Microsoft.AspNetCore.Mvc;
using GestaoEspacosDesportivos.Dominio.Reservas;
using GestaoEspacosDesportivos.Dominio.Espacos;
using GestaoEspacosDesportivos.Dominio.Utilizadores;
using GestaoEspacosDesportivos.Servicos;
using GestaoEspacosDesportivos.Excecoes;

namespace GestaoEspacosDesportivos.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ReservasController : ControllerBase
{
    private readonly GestorReservas gestorReservas;
    private readonly GestorEspacos gestorEspacos;
    private readonly GestorUtilizadores gestorUtilizadores;
    private readonly SessaoAutenticacao sessao;

    public ReservasController(
        GestorReservas gestorReservas,
        GestorEspacos gestorEspacos,
        GestorUtilizadores gestorUtilizadores,
        SessaoAutenticacao sessao)
    {
        this.gestorReservas = gestorReservas ?? throw new ArgumentNullException(nameof(gestorReservas));
        this.gestorEspacos = gestorEspacos ?? throw new ArgumentNullException(nameof(gestorEspacos));
        this.gestorUtilizadores = gestorUtilizadores ?? throw new ArgumentNullException(nameof(gestorUtilizadores));
        this.sessao = sessao ?? throw new ArgumentNullException(nameof(sessao));
    }

    [HttpGet]
    public IActionResult ListarTodas()
    {
        List<Reserva> lista = gestorReservas.ListarTodas();
        return Ok(lista.Select(MapearReserva));
    }

    [HttpGet("minhas/{utilizadorId}")]
    public IActionResult ListarMinhas(string utilizadorId)
    {
        List<Reserva> lista = gestorReservas.ListarPorUtilizador(utilizadorId);
        return Ok(lista.Select(MapearReserva));
    }

    [HttpGet("{id}")]
    public IActionResult Detalhe(string id)
    {
        try
        {
            Reserva reserva = gestorReservas.ObterPorId(id);
            return Ok(MapearReserva(reserva));
        }
        catch (DadosInvalidosException ex)
        {
            return NotFound(new { sucesso = false, mensagem = ex.Message });
        }
    }

    [HttpPost]
    public IActionResult Criar([FromBody] CriarReservaDto dados)
    {
        try
        {
            if (dados == null)
            {
                return BadRequest(new { sucesso = false, mensagem = "Dados da reserva inválidos." });
            }

            Utilizador? utilizador = null;
            if (!string.IsNullOrWhiteSpace(dados.UtilizadorId))
            {
                utilizador = gestorUtilizadores.ObterPorId(dados.UtilizadorId);
            }
            else
            {
                utilizador = sessao.ObterUtilizador();
            }

            if (utilizador == null)
            {
                return Unauthorized(new { sucesso = false, mensagem = "É necessário estar autenticado para efetuar uma reserva." });
            }

            EspacoDesportivo espaco = gestorEspacos.ObterPorId(dados.EspacoId);
            DateOnly data = DateOnly.Parse(dados.Data);
            TimeOnly horaInicio = TimeOnly.Parse(dados.HoraInicio);
            TimeOnly horaFim = TimeOnly.Parse(dados.HoraFim);

            Reserva novaReserva = gestorReservas.CriarReserva(
                utilizador,
                espaco,
                data,
                horaInicio,
                horaFim,
                dados.Equipamentos
            );

            return CreatedAtAction(nameof(Detalhe), new { id = novaReserva.Id }, new
            {
                sucesso = true,
                mensagem = "Reserva registada com sucesso (Pendente de aprovação).",
                reserva = MapearReserva(novaReserva)
            });
        }
        catch (ConflitoHorariosException ex)
        {
            return Conflict(new { sucesso = false, tipo = "ConflitoHorarios", mensagem = ex.Message });
        }
        catch (ValidacaoDominioException ex)
        {
            return BadRequest(new { sucesso = false, mensagem = ex.Message });
        }
        catch (DadosInvalidosException ex)
        {
            return BadRequest(new { sucesso = false, mensagem = ex.Message });
        }
        catch (EspacoInexistenteException ex)
        {
            return NotFound(new { sucesso = false, mensagem = ex.Message });
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { sucesso = false, mensagem = $"Erro ao processar reserva: {ex.Message}" });
        }
    }

    [HttpPut("{id}/confirmar")]
    public IActionResult Confirmar(string id)
    {
        try
        {
            sessao.ExigirAdministrador();
            gestorReservas.ConfirmarReserva(id);
            return Ok(new { sucesso = true, mensagem = $"Reserva #{id} confirmada com sucesso!" });
        }
        catch (AcessoNaoAutorizadoException ex)
        {
            return StatusCode(403, new { sucesso = false, mensagem = ex.Message });
        }
        catch (Exception ex)
        {
            return BadRequest(new { sucesso = false, mensagem = ex.Message });
        }
    }

    [HttpPut("{id}/cancelar")]
    public IActionResult Cancelar(string id, [FromQuery] string? utilizadorId = null)
    {
        try
        {
            Utilizador? utilizador = null;
            if (!string.IsNullOrWhiteSpace(utilizadorId))
            {
                utilizador = gestorUtilizadores.ObterPorId(utilizadorId);
            }
            else
            {
                utilizador = sessao.ObterUtilizador();
            }

            if (utilizador == null)
            {
                return Unauthorized(new { sucesso = false, mensagem = "Autenticação requerida para cancelar a reserva." });
            }

            gestorReservas.CancelarReserva(id, utilizador);
            return Ok(new { sucesso = true, mensagem = $"Reserva #{id} cancelada com sucesso." });
        }
        catch (Exception ex)
        {
            return BadRequest(new { sucesso = false, mensagem = ex.Message });
        }
    }

    [HttpPut("{id}/concluir")]
    public IActionResult Concluir(string id)
    {
        try
        {
            sessao.ExigirAdministrador();
            gestorReservas.ConcluirReserva(id);
            return Ok(new { sucesso = true, mensagem = $"Reserva #{id} marcada como concluída." });
        }
        catch (AcessoNaoAutorizadoException ex)
        {
            return StatusCode(403, new { sucesso = false, mensagem = ex.Message });
        }
        catch (Exception ex)
        {
            return BadRequest(new { sucesso = false, mensagem = ex.Message });
        }
    }

    private static object MapearReserva(Reserva r)
    {
        return new
        {
            id = r.Id,
            data = r.Data.ToString("yyyy-MM-dd"),
            horaInicio = r.HoraInicio.ToString("HH:mm"),
            horaFim = r.HoraFim.ToString("HH:mm"),
            duracaoHoras = r.DuracaoHoras(),
            estado = r.Estado.ToString(),
            custoTotal = r.CalcularCustoTotal(),
            espaco = new
            {
                id = r.Espaco.Id,
                nome = r.Espaco.Nome,
                tipo = r.Espaco.Tipo.ToString(),
                localizacao = r.Espaco.Localizacao
            },
            utilizador = new
            {
                id = r.Utilizador.Id,
                nome = r.Utilizador.Nome,
                email = r.Utilizador.Email
            },
            equipamentos = r.ItensEquipamento.Select(i => new
            {
                id = i.Equipamento.Id,
                nome = i.Equipamento.Nome,
                quantidade = i.QuantidadeRequisitada
            }).ToList()
        };
    }
}

public class CriarReservaDto
{
    public string? UtilizadorId { get; set; }
    public string EspacoId { get; set; } = string.Empty;
    public string Data { get; set; } = string.Empty;
    public string HoraInicio { get; set; } = string.Empty;
    public string HoraFim { get; set; } = string.Empty;
    public Dictionary<string, int>? Equipamentos { get; set; }
}
