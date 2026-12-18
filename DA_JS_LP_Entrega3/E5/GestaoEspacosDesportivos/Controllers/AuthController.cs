using Microsoft.AspNetCore.Mvc;
using GestaoEspacosDesportivos.Dominio.Utilizadores;
using GestaoEspacosDesportivos.Servicos;
using GestaoEspacosDesportivos.Excecoes;

namespace GestaoEspacosDesportivos.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AuthController : ControllerBase
{
    private readonly GestorUtilizadores gestorUtilizadores;
    private readonly SessaoAutenticacao sessao;

    public AuthController(GestorUtilizadores gestorUtilizadores, SessaoAutenticacao sessao)
    {
        this.gestorUtilizadores = gestorUtilizadores ?? throw new ArgumentNullException(nameof(gestorUtilizadores));
        this.sessao = sessao ?? throw new ArgumentNullException(nameof(sessao));
    }

    [HttpPost("login")]
    public IActionResult Login([FromBody] LoginDto dados)
    {
        try
        {
            if (dados == null || string.IsNullOrWhiteSpace(dados.Email) || string.IsNullOrWhiteSpace(dados.Password))
            {
                return BadRequest(new { sucesso = false, mensagem = "Email e password são obrigatórios." });
            }

            Utilizador utilizador = gestorUtilizadores.Autenticar(dados.Email, dados.Password);
            sessao.Iniciar(utilizador);

            return Ok(new
            {
                sucesso = true,
                mensagem = "Autenticação efetuada com sucesso.",
                utilizador = new
                {
                    id = utilizador.Id,
                    nome = utilizador.Nome,
                    email = utilizador.Email,
                    perfil = utilizador.Perfil.ToString(),
                    podeGerir = utilizador.PodeGerirInstalacoes()
                }
            });
        }
        catch (LoginInvalidoException ex)
        {
            return Unauthorized(new { sucesso = false, mensagem = ex.Message });
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { sucesso = false, mensagem = $"Erro interno: {ex.Message}" });
        }
    }

    [HttpPost("registo")]
    public IActionResult Registo([FromBody] RegistoDto dados)
    {
        try
        {
            if (dados == null)
            {
                return BadRequest(new { sucesso = false, mensagem = "Dados de registo inválidos." });
            }

            PerfilUtilizador perfilEnum = dados.IsAdmin ? PerfilUtilizador.Administrador : PerfilUtilizador.UtilizadorNormal;
            Utilizador novoUtilizador = gestorUtilizadores.Registar(
                dados.Nome,
                dados.Email,
                dados.Password,
                perfilEnum,
                dados.InfoEspecifica ?? (dados.IsAdmin ? "Administração" : $"S-{DateTime.Now.Ticks % 10000}"),
                dados.Telefone ?? "910000000"
            );

            sessao.Iniciar(novoUtilizador);

            return Ok(new
            {
                sucesso = true,
                mensagem = "Conta criada com sucesso.",
                utilizador = new
                {
                    id = novoUtilizador.Id,
                    nome = novoUtilizador.Nome,
                    email = novoUtilizador.Email,
                    perfil = novoUtilizador.Perfil.ToString(),
                    podeGerir = novoUtilizador.PodeGerirInstalacoes()
                }
            });
        }
        catch (DadosInvalidosException ex)
        {
            return BadRequest(new { sucesso = false, mensagem = ex.Message });
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { sucesso = false, mensagem = $"Erro ao registar: {ex.Message}" });
        }
    }

    [HttpPost("logout")]
    public IActionResult Logout()
    {
        sessao.Terminar();
        return Ok(new { sucesso = true, mensagem = "Sessão terminada." });
    }

    [HttpGet("utilizador-atual")]
    public IActionResult ObterUtilizadorAtual()
    {
        Utilizador? user = sessao.ObterUtilizador();
        if (user == null)
        {
            return Ok(new { autenticado = false });
        }

        return Ok(new
        {
            autenticado = true,
            utilizador = new
            {
                id = user.Id,
                nome = user.Nome,
                email = user.Email,
                perfil = user.Perfil.ToString(),
                podeGerir = user.PodeGerirInstalacoes()
            }
        });
    }

    [HttpGet("utilizadores")]
    public IActionResult ListarUtilizadores()
    {
        List<Utilizador> lista = gestorUtilizadores.ListarTodos();
        return Ok(lista.Select(u => new
        {
            id = u.Id,
            nome = u.Nome,
            email = u.Email,
            perfil = u.Perfil.ToString(),
            podeGerir = u.PodeGerirInstalacoes()
        }));
    }
}

public class LoginDto
{
    public string Email { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
}

public class RegistoDto
{
    public string Nome { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
    public bool IsAdmin { get; set; } = false;
    public string? InfoEspecifica { get; set; }
    public string? Telefone { get; set; }
}
