using GestaoEspacosDesportivos.Dominio.Utilizadores;
using GestaoEspacosDesportivos.Excecoes;

namespace GestaoEspacosDesportivos.Servicos;

/// <summary>
/// Gere o estado da sessão do utilizador autenticado na aplicação web.
/// </summary>
public class SessaoAutenticacao
{
    private Utilizador? utilizadorAtual;

    /// <summary>
    /// Regista o utilizador autenticado na sessão em memória.
    /// </summary>
    /// <param name="utilizador">Utilizador validado pelo serviço de autenticação.</param>
    public void Iniciar(Utilizador utilizador)
    {
        utilizadorAtual = utilizador ?? throw new ArgumentNullException(nameof(utilizador));
    }

    /// <summary>
    /// Limpa a referência do utilizador autenticado, encerrando a sessão.
    /// </summary>
    public void Terminar()
    {
        utilizadorAtual = null;
    }

    /// <summary>
    /// Devolve o utilizador atualmente autenticado ou null se não houver sessão ativa.
    /// </summary>
    public Utilizador? ObterUtilizador()
    {
        return utilizadorAtual;
    }

    /// <summary>
    /// Indica se existe um utilizador autenticado na sessão atual.
    /// </summary>
    public bool EstaAutenticado()
    {
        return utilizadorAtual != null;
    }

    /// <summary>
    /// Valida polimorficamente se o utilizador atual possui permissões de Administrador.
    /// Lança <see cref="AcessoNaoAutorizadoException"/> caso contrário.
    /// </summary>
    public void ExigirAdministrador()
    {
        if (utilizadorAtual == null || !utilizadorAtual.PodeGerirInstalacoes())
        {
            throw new AcessoNaoAutorizadoException("Operação restrita a utilizadores com perfil de Administrador.");
        }
    }
}
