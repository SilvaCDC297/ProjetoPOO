using GestaoEspacosDesportivos.Dominio.Utilizadores;
using GestaoEspacosDesportivos.Excecoes;

namespace GestaoEspacosDesportivos.Servicos;

/// <summary>
/// Gere o estado da sessão do utilizador autenticado na aplicação web.
/// </summary>
public class SessaoAutenticacao
{
    private Utilizador? utilizadorAtual;

    public void Iniciar(Utilizador utilizador)
    {
        utilizadorAtual = utilizador ?? throw new ArgumentNullException(nameof(utilizador));
    }

    public void Terminar()
    {
        utilizadorAtual = null;
    }

    public Utilizador? ObterUtilizador()
    {
        return utilizadorAtual;
    }

    public bool EstaAutenticado()
    {
        return utilizadorAtual != null;
    }

    public void ExigirAdministrador()
    {
        if (utilizadorAtual == null || !utilizadorAtual.PodeGerirInstalacoes())
        {
            throw new AcessoNaoAutorizadoException("Operação restrita a utilizadores com perfil de Administrador.");
        }
    }
}
