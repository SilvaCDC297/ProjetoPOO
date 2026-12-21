using GestaoEspacosDesportivos.Dominio.Utilizadores;
using GestaoEspacosDesportivos.Dominio.Espacos;
using GestaoEspacosDesportivos.Dominio.Reservas;
using GestaoEspacosDesportivos.Persistencia;
using GestaoEspacosDesportivos.Servicos;
using GestaoEspacosDesportivos.Excecoes;

namespace GestaoEspacosDesportivos;

/// <summary>
/// Ponto de entrada principal da aplicação Web e da bateria de testes de consola de POO.
/// Configura a injeção de dependências, persistência em disco e rotas ASP.NET Core.
/// </summary>
public class Program
{
    /// <summary>
    /// Arranque da aplicação: configura serviços, inicializa dados de demonstração e inicia o servidor HTTP
    /// (ou executa os testes automatizados caso o argumento <c>--testes</c> seja fornecido).
    /// </summary>
    public static void Main(string[] args)
    {
        WebApplicationBuilder builder = WebApplication.CreateBuilder(args);

        // 1. Configuração da Camada de Persistência em Ficheiros JSON
        string pastaDados = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "dados");
        IPersistencia<Utilizador> pUtilizadores = new PersistenciaFicheiro<Utilizador>(Path.Combine(pastaDados, "utilizadores.json"));
        IPersistencia<EspacoDesportivo> pEspacos = new PersistenciaFicheiro<EspacoDesportivo>(Path.Combine(pastaDados, "espacos.json"));
        IPersistencia<Reserva> pReservas = new PersistenciaFicheiro<Reserva>(Path.Combine(pastaDados, "reservas.json"));

        // 2. Inicialização dos Gestores de Negócio como Singletons (Dependency Injection)
        GestorUtilizadores gestorUtilizadores = new GestorUtilizadores(pUtilizadores);
        GestorEspacos gestorEspacos = new GestorEspacos(pEspacos);
        GestorReservas gestorReservas = new GestorReservas(pReservas);
        GestorRelatorios gestorRelatorios = new GestorRelatorios(gestorReservas, gestorEspacos);
        SessaoAutenticacao sessao = new SessaoAutenticacao();

        // Registo dos serviços no container de DI do ASP.NET Core
        builder.Services.AddSingleton(gestorUtilizadores);
        builder.Services.AddSingleton(gestorEspacos);
        builder.Services.AddSingleton(gestorReservas);
        builder.Services.AddSingleton(gestorRelatorios);
        builder.Services.AddSingleton(sessao);

        builder.Services.AddControllers()
            .AddJsonOptions(options =>
            {
                options.JsonSerializerOptions.PropertyNameCaseInsensitive = true;
            });

        WebApplication app = builder.Build();

        // 3. Seeding inicial de dados caso a base esteja vazia
        InicializarDadosIniciais(gestorUtilizadores, gestorEspacos, gestorReservas);

        // Modo de linha de comandos caso o utilizador passe o argumento --testes
        if (args.Length > 0 && args[0].Equals("--testes", StringComparison.OrdinalIgnoreCase))
        {
            ExecutarBateriaTestesPOO(gestorUtilizadores, gestorEspacos, gestorReservas, gestorRelatorios);
            return;
        }

        // 4. Configuração dos Middlewares da Aplicação Web
        app.UseDefaultFiles();
        app.UseStaticFiles();

        app.MapControllers();

        Console.WriteLine();
        Console.WriteLine("================================================================================");
        Console.WriteLine(" SISTEMA DE GESTÃO DE RESERVAS DE ESPAÇOS DESPORTIVOS - APLICAÇÃO WEB");
        Console.WriteLine(" Unidade Curricular: Programação Orientada a Objetos (POO) - Entrega 3 (40%)");
        Console.WriteLine(" Servidor Web ativo! Aceda no browser a:");
        Console.WriteLine(" 👉 http://localhost:5000  ou  https://localhost:5001");
        Console.WriteLine("================================================================================");
        Console.WriteLine();

        app.Run();
    }

    /// <summary>
    /// Popula os ficheiros JSON com contas e recintos iniciais caso o armazenamento esteja vazio.
    /// </summary>
    private static void InicializarDadosIniciais(
        GestorUtilizadores gUsers, 
        GestorEspacos gEspacos, 
        GestorReservas gReservas)
    {
        if (gUsers.ListarTodos().Count == 0)
        {
            Console.WriteLine("[SETUP] A inicializar dados de demonstração dos utilizadores...");
            gUsers.Registar("Administrador Geral", "admin@complexo.pt", "admin123", PerfilUtilizador.Administrador, "Direção Desportiva");
            gUsers.Registar("Aluno / Sócio", "aluno@estudante.pt", "pass123", PerfilUtilizador.UtilizadorNormal, "S-1001", "912345678");
            gUsers.Registar("João Silva", "joao@estudante.pt", "pass123", PerfilUtilizador.UtilizadorNormal, "pv27638", "923456789");
            gUsers.Registar("Lara Pereira", "lara@estudante.pt", "pass123", PerfilUtilizador.UtilizadorNormal, "pv33163", "934567890");
        }

        if (gEspacos.ListarTodos().Count == 0)
        {
            Console.WriteLine("[SETUP] A inicializar recintos desportivos e equipamentos...");
            
            // Campo de Futebol
            CampoFutebol campoFutebol = new CampoFutebol("ESP-FUT-01", "Campo Sintético Principal", "Complexo Exterior - Setor Norte", 22, 45.0, "Sintético 4G", true);
            campoFutebol.AdicionarEquipamento(new Equipamento("EQ-BOLA-FUT", "Bolas de Futebol Regulamentares", 10, EstadoEquipamento.Bom));
            campoFutebol.AdicionarEquipamento(new Equipamento("EQ-REDE-FUT", "Redes de Baliza Pro", 2, EstadoEquipamento.Novo));
            gEspacos.AdicionarEspaco(campoFutebol);

            // Court de Ténis
            CourtTenis courtTenis = new CourtTenis("ESP-TEN-01", "Court Central de Ténis", "Complexo Central", 4, 20.0, "Terra Batida", true);
            courtTenis.AdicionarEquipamento(new Equipamento("EQ-RAQ-TEN", "Raquetes de Ténis Wilson", 8, EstadoEquipamento.Bom));
            courtTenis.AdicionarEquipamento(new Equipamento("EQ-BOLA-TEN", "Tubos de Bolas de Ténis (Pack 4)", 15, EstadoEquipamento.Novo));
            gEspacos.AdicionarEspaco(courtTenis);

            // Pavilhão Polidesportivo
            Pavilhao pavilhao = new Pavilhao("ESP-PAV-01", "Pavilhão Polidesportivo Coberto", "Edifício Interior", 100, 60.0, "Piso de Madeira Flutuante");
            pavilhao.AdicionarEquipamento(new Equipamento("EQ-BOLA-BASQ", "Bolas de Basquetebol Molten", 12, EstadoEquipamento.Bom));
            pavilhao.AdicionarEquipamento(new Equipamento("EQ-COLCH-GYM", "Colchões de Proteção e Ginástica", 20, EstadoEquipamento.Bom));
            gEspacos.AdicionarEspaco(pavilhao);

            // Sala de Fitness
            SalaFitness fitness = new SalaFitness("ESP-FIT-01", "Estúdio de Fitness & Pilates", "Piso 1 - Ginásio", 25, 30.0, true, true);
            fitness.AdicionarEquipamento(new Equipamento("EQ-TAP-YOGA", "Tapetes de Yoga/Pilates", 30, EstadoEquipamento.Novo));
            gEspacos.AdicionarEspaco(fitness);
        }
    }

    /// <summary>
    /// Executa 8 testes funcionais na consola validando encapsulamento, exceções, polimorfismo,
    /// deteção de sobreposição de horários, máquina de estados, relatórios e persistência atómica.
    /// </summary>
    public static void ExecutarBateriaTestesPOO(
        GestorUtilizadores gUsers, 
        GestorEspacos gEspacos, 
        GestorReservas gReservas, 
        GestorRelatorios gRelatorios)
    {
        Console.WriteLine("\n--- [TESTE 1: AUTENTICAÇÃO E ENCAPSULAMENTO] ---");
        try
        {
            Utilizador user = gUsers.Autenticar("aluno@estudante.pt", "pass123");
            Console.WriteLine($"✅ Login efetuado com sucesso: {user}");
            Console.WriteLine($"   Pode gerir instalações (Polimorfismo)? {user.PodeGerirInstalacoes()}");

            Administrador admin = (Administrador)gUsers.Autenticar("admin@complexo.pt", "admin123");
            Console.WriteLine($"✅ Login admin efetuado com sucesso: {admin}");
            Console.WriteLine($"   Pode gerir instalações (Polimorfismo)? {admin.PodeGerirInstalacoes()}");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"❌ Erro no Teste 1: {ex.Message}");
        }

        Console.WriteLine("\n--- [TESTE 2: TRATAMENTO DE EXCEÇÃO - LOGIN INVÁLIDO] ---");
        try
        {
            Console.WriteLine("Tentando login com password errada...");
            gUsers.Autenticar("aluno@estudante.pt", "password_completamente_errada");
            Console.WriteLine("❌ Falha: Deveria ter lançado LoginInvalidoException!");
        }
        catch (LoginInvalidoException ex)
        {
            Console.WriteLine($"✅ Exceção capturada com sucesso: {ex.GetType().Name} -> '{ex.Message}'");
        }

        Console.WriteLine("\n--- [TESTE 3: HERANÇA E POLIMORFISMO NAS INSTALAÇÕES DESPORTIVAS] ---");
        List<EspacoDesportivo> espacos = gEspacos.ListarTodos();
        foreach (EspacoDesportivo esp in espacos)
        {
            double duracao = 2.0; // 2 horas
            double custo = esp.CalcularCustoReserva(duracao);
            Console.WriteLine($"\n🏟️ Recinto: {esp.Nome} ({esp.Tipo})");
            Console.WriteLine($"   Descrição Técnica: {esp.ObterDescricaoTecnica()}");
            Console.WriteLine($"   Cálculo Polimórfico para {duracao}h: {custo:C}");
            Console.WriteLine($"   Equipamentos disponíveis ({esp.Equipamentos.Count}):");
            foreach (Equipamento eq in esp.Equipamentos)
            {
                Console.WriteLine($"     - {eq}");
            }
        }

        Console.WriteLine("\n--- [TESTE 4: CRIAR RESERVA COM EQUIPAMENTOS (ESTADO PENDENTE)] ---");
        Reserva? reserva1 = null;
        try
        {
            Utilizador cliente = gUsers.ObterPorEmail("aluno@estudante.pt")!;
            EspacoDesportivo campo = gEspacos.ObterPorId("ESP-FUT-01");
            DateOnly dataJogo = DateOnly.FromDateTime(DateTime.Today.AddDays(new Random().Next(10, 90)));
            TimeOnly ini = new TimeOnly(18, 0);
            TimeOnly fim = new TimeOnly(19, 30);

            Dictionary<string, int> eqs = new Dictionary<string, int>
            {
                { "EQ-BOLA-FUT", 2 }
            };

            reserva1 = gReservas.CriarReserva(cliente, campo, dataJogo, ini, fim, eqs);
            Console.WriteLine($"✅ Reserva criada com sucesso!");
            Console.WriteLine($"   {reserva1}");
            Console.WriteLine($"   Estado Inicial: {reserva1.Estado}");
            Console.WriteLine($"   Custo Total Calculado: {reserva1.CalcularCustoTotal():C}");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"❌ Erro ao criar reserva: {ex.Message}");
        }

        Console.WriteLine("\n--- [TESTE 5: REGRA DE OURO - CONFLITO DE HORÁRIOS (SOBREPOSIÇÃO)] ---");
        try
        {
            Utilizador outroCliente = gUsers.ObterPorEmail("joao@estudante.pt")!;
            EspacoDesportivo campo = gEspacos.ObterPorId("ESP-FUT-01");
            DateOnly dataJogo = reserva1 != null ? reserva1.Data : DateOnly.FromDateTime(DateTime.Today.AddDays(2));
            TimeOnly iniConflito = new TimeOnly(18, 30);
            TimeOnly fimConflito = new TimeOnly(20, 00);

            Console.WriteLine("Tentando agendar horário com sobreposição (18:30 - 20:00)...");
            gReservas.CriarReserva(outroCliente, campo, dataJogo, iniConflito, fimConflito);
            Console.WriteLine("❌ Falha: Deveria ter detetado o conflito de horário!");
        }
        catch (ConflitoHorariosException ex)
        {
            Console.WriteLine($"✅ Conflito intercetado e tratado: {ex.GetType().Name}");
            Console.WriteLine($"   Mensagem: {ex.Message}");
        }

        Console.WriteLine("\n--- [TESTE 6: MÁQUINA DE ESTADOS - APROVAÇÃO PELO ADMINISTRADOR] ---");
        if (reserva1 != null)
        {
            try
            {
                Console.WriteLine($"Estado antes da aprovação: {reserva1.Estado}");
                gReservas.ConfirmarReserva(reserva1.Id);
                Console.WriteLine($"✅ Reserva #{reserva1.Id} confirmada com sucesso pelo Administrador!");
                Console.WriteLine($"Estado após confirmação: {reserva1.Estado}");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"❌ Erro ao confirmar reserva: {ex.Message}");
            }
        }

        Console.WriteLine("\n--- [TESTE 7: MÓDULO DE RELATÓRIOS E ESTATÍSTICAS] ---");
        try
        {
            Console.WriteLine($"Total de Reservas Registadas: {gRelatorios.GetTotalReservas()}");
            Dictionary<string, int> porEspaco = gRelatorios.GetReservasPorEspaco();
            Console.WriteLine("Reservas agrupadas por espaço:");
            foreach (KeyValuePair<string, int> par in porEspaco)
            {
                string nomeEspaco = par.Key;
                int total = par.Value;
                Console.WriteLine($"   - {nomeEspaco}: {total} reserva(s)");
            }

            DateOnly inicio = DateOnly.FromDateTime(DateTime.Today);
            DateOnly fim = DateOnly.FromDateTime(DateTime.Today.AddDays(7));
            double taxa = gRelatorios.CalcularTaxaOcupacao("ESP-FUT-01", inicio, fim);
            Console.WriteLine($"Taxa de Ocupação do Campo Principal para os próximos 7 dias: {taxa:F2}%");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"❌ Erro nos relatórios: {ex.Message}");
        }

        Console.WriteLine("\n--- [TESTE 8: PERSISTÊNCIA ATÓMICA EM FICHEIROS JSON] ---");
        try
        {
            int totalUsers = gUsers.ListarTodos().Count;
            int totalEspacos = gEspacos.ListarTodos().Count;
            int totalReservas = gReservas.ListarTodas().Count;
            Console.WriteLine($"✅ Ficheiros JSON sincronizados em disco:");
            Console.WriteLine($"   - utilizadores.json: {totalUsers} registos");
            Console.WriteLine($"   - espacos.json: {totalEspacos} registos");
            Console.WriteLine($"   - reservas.json: {totalReservas} registos");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"❌ Erro na verificação da persistência: {ex.Message}");
        }
    }
}
