using Microsoft.AspNetCore.Mvc;
using GestaoEspacosDesportivos.Dominio.Utilizadores;
using GestaoEspacosDesportivos.Servicos;
using GestaoEspacosDesportivos.Excecoes;

namespace GestaoEspacosDesportivos.Controllers;

/// <summary>
/// Controlador REST responsável pela autenticação, registo, término de sessão e consulta de utilizadores.
/// Implementa os casos de uso UC01 (Registar) e UC02 (Autenticar).
/// </summary>
[ApiController]
[Route("api/[controller]")]
public class AuthController : ControllerBase
{
    private readonly GestorUtilizadores gestorUtilizadores;
    private readonly SessaoAutenticacao sessao;

    /// <summary>
    /// Inicializa o controlador de autenticação com os serviços injetados pelo container de DI.
    /// </summary>
    /// <param name="gestorUtilizadores">Serviço de gestão e validação de utilizadores.</param>
    /// <param name="sessao">Serviço de gestão do estado de sessão ativa.</param>
    public AuthController(GestorUtilizadores gestorUtilizadores, SessaoAutenticacao sessao)
    {
        this.gestorUtilizadores = gestorUtilizadores ?? throw new ArgumentNullException(nameof(gestorUtilizadores));
        this.sessao = sessao ?? throw new ArgumentNullException(nameof(sessao));
    }

    /// <summary>
    /// Autentica um utilizador através de email e palavra-passe e inicia a respetiva sessão.
    /// </summary>
    /// <param name="dados">Credenciais submetidas pelo cliente web.</param>
    /// <returns>HTTP 200 com o perfil do utilizador em caso de sucesso, ou 401 se as credenciais falharem.</returns>
    [HttpPost("login")]
    public IActionResult Login([FromBody] LoginDto dados)
    {
        try
        {
            if (dados == null || string.IsNullOrWhiteSpace(dados.Email) || string.IsNullOrWhiteSpace(dados.Password))
            {
                return BadRequest(new { sucesso = false, mensagem = "Email e password são obrigatórios." });
            }

            // Delega a validação da hash SHA-256 ao serviço de utilizadores (lança LoginInvalidoException se falhar)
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

    /// <summary>
    /// Regista uma nova conta de Sócio/Atleta ou Administrador e inicia sessão automaticamente.
    /// </summary>
    /// <param name="dados">Dados de registo preenchidos no formulário.</param>
    /// <returns>HTTP 200 com os dados da conta criada ou 400 se o email já existir/for inválido.</returns>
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

    /// <summary>
    /// Termina a sessão do utilizador atualmente autenticado no servidor.
    /// </summary>
    [HttpPost("logout")]
    public IActionResult Logout()
    {
        sessao.Terminar();
        return Ok(new { sucesso = true, mensagem = "Sessão terminada." });
    }

    /// <summary>
    /// Devolve informação resumida sobre o utilizador atualmente autenticado, caso exista sessão ativa.
    /// </summary>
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

    /// <summary>
    /// Lista todos os utilizadores registados sem expor as respetivas hashes de palavra-passe.
    /// </summary>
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

/// <summary>
/// Objeto de transferência de dados (DTO) para pedidos de início de sessão.
/// </summary>
public class LoginDto
{
    public string Email { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
}

/// <summary>
/// Objeto de transferência de dados (DTO) para criação de novas contas de utilizador.
/// </summary>
public class RegistoDto
{
    public string Nome { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
    public bool IsAdmin { get; set; } = false;
    public string? InfoEspecifica { get; set; }
    public string? Telefone { get; set; }
}
