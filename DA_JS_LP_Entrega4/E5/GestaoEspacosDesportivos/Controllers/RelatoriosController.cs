using Microsoft.AspNetCore.Mvc;
using GestaoEspacosDesportivos.Servicos;
using GestaoEspacosDesportivos.Dominio.Espacos;

namespace GestaoEspacosDesportivos.Controllers;

/// <summary>
/// Controlador REST dedicado à geração de estatísticas agregadas e taxas de ocupação dos espaços.
/// </summary>
[ApiController]
[Route("api/[controller]")]
public class RelatoriosController : ControllerBase
{
    private readonly GestorRelatorios gestorRelatorios;
    private readonly GestorEspacos gestorEspacos;
    private readonly GestorReservas gestorReservas;

    /// <summary>
    /// Inicializa o controlador de relatórios com os serviços de análise, espaços e reservas.
    /// </summary>
    public RelatoriosController(
        GestorRelatorios gestorRelatorios,
        GestorEspacos gestorEspacos,
        GestorReservas gestorReservas)
    {
        this.gestorRelatorios = gestorRelatorios ?? throw new ArgumentNullException(nameof(gestorRelatorios));
        this.gestorEspacos = gestorEspacos ?? throw new ArgumentNullException(nameof(gestorEspacos));
        this.gestorReservas = gestorReservas ?? throw new ArgumentNullException(nameof(gestorReservas));
    }

    /// <summary>
    /// Devolve os indicadores principais do painel administrativo (totais e taxas de ocupação a 7 dias).
    /// </summary>
    [HttpGet("painel")]
    public IActionResult ObterPainel()
    {
        int totalReservas = gestorRelatorios.GetTotalReservas();
        Dictionary<string, int> reservasPorEspaco = gestorRelatorios.GetReservasPorEspaco();

        DateOnly hoje = DateOnly.FromDateTime(DateTime.Today);
        DateOnly proximaSemana = hoje.AddDays(7);

        List<EspacoDesportivo> espacos = gestorEspacos.ListarEspacos();
        List<object> taxasOcupacao = new List<object>();

        // Calcula a taxa de ocupação individual de cada recinto para a janela semanal seguinte
        foreach (EspacoDesportivo espaco in espacos)
        {
            double taxa = gestorRelatorios.CalcularTaxaOcupacao(espaco.Id, hoje, proximaSemana);
            taxasOcupacao.Add(new
            {
                espacoId = espaco.Id,
                nome = espaco.Nome,
                tipo = espaco.Tipo.ToString(),
                taxaPercentual = Math.Round(taxa, 2)
            });
        }

        return Ok(new
        {
            totalReservas = totalReservas,
            totalEspacos = espacos.Count,
            reservasPorEspaco = reservasPorEspaco.Select(kv => new { espaco = kv.Key, total = kv.Value }),
            taxasOcupacaoProximos7Dias = taxasOcupacao
        });
    }

    /// <summary>
    /// Calcula a taxa de ocupação percentual de um recinto num intervalo de datas personalizado.
    /// </summary>
    /// <param name="espacoId">Identificador do espaço desportivo.</param>
    /// <param name="inicio">Data inicial (formato yyyy-MM-dd). Opcional; assume hoje por omissão.</param>
    /// <param name="fim">Data final (formato yyyy-MM-dd). Opcional; assume +7 dias por omissão.</param>
    [HttpGet("ocupacao/{espacoId}")]
    public IActionResult CalcularOcupacao(string espacoId, [FromQuery] string? inicio = null, [FromQuery] string? fim = null)
    {
        DateOnly dataInicio = string.IsNullOrWhiteSpace(inicio) 
            ? DateOnly.FromDateTime(DateTime.Today) 
            : DateOnly.Parse(inicio);

        DateOnly dataFim = string.IsNullOrWhiteSpace(fim) 
            ? dataInicio.AddDays(7) 
            : DateOnly.Parse(fim);

        double taxa = gestorRelatorios.CalcularTaxaOcupacao(espacoId, dataInicio, dataFim);

        return Ok(new
        {
            espacoId = espacoId,
            inicio = dataInicio.ToString("yyyy-MM-dd"),
            fim = dataFim.ToString("yyyy-MM-dd"),
            taxaOcupacaoPercentual = Math.Round(taxa, 2)
        });
    }
}
