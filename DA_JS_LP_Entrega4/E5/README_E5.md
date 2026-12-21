# Elemento E5 (2%) - Código-Fonte Comentado e Documentado
## Unidade Curricular: Programação Orientada a Objetos (POO) - Entrega 4
### Projeto: Gestão de Reservas de Espaços Desportivos

---

## 1. Documentação do Código-Fonte

Na **Entrega 4**, toda a base de código C# em `GestaoEspacosDesportivos/` foi integralmente documentada com **XML Docstrings** (`/// <summary>`, `<param>`, `<returns>`) e comentários explicativos em português:

- **Controladores REST (`Controllers/`):**
  - [`AuthController.cs`](GestaoEspacosDesportivos/Controllers/AuthController.cs) — Autenticação, registo, logout e listagem sem expor hashes.
  - [`EspacosController.cs`](GestaoEspacosDesportivos/Controllers/EspacosController.cs) — Catálogo CRUD e instanciação polimórfica dos 4 tipos de recinto.
  - [`ReservasController.cs`](GestaoEspacosDesportivos/Controllers/ReservasController.cs) — Criação de reservas, conflitos HTTP 409, aprovação, conclusão e cancelamento.
  - [`RelatoriosController.cs`](GestaoEspacosDesportivos/Controllers/RelatoriosController.cs) — Painel analítico e cálculo de taxa de ocupação.
- **Domínio & Exceções (`Dominio/` e `Excecoes/`):**
  - `Utilizador` (`UtilizadorNormal`, `Administrador`), `EspacoDesportivo` (`CampoFutebol`, `CourtTenis`, `Pavilhao`, `SalaFitness`), `Reserva`, `Equipamento` e hierarquia de exceções tipadas.
- **Serviços & Persistência (`Servicos/` e `Persistencia/`):**
  - `GestorUtilizadores`, `GestorEspacos`, `GestorReservas`, `GestorRelatorios`, `SessaoAutenticacao` e escrita atómica JSON em `PersistenciaFicheiro<T>`.
- **Tipagem Estrita:** 0 ocorrências da palavra-chave `var` em todo o projeto.

---

## 2. Como Executar

A partir da pasta `GestaoEspacosDesportivos`:

```bash
# Compilar o projeto
dotnet build

# Iniciar a aplicação Web (http://localhost:5000)
dotnet run

# Executar os 8 testes automatizados na consola
dotnet run -- --testes
```

---

## 3. Contas de Demonstração

| Perfil | Email | Palavra-passe | Permissões |
| :--- | :--- | :--- | :--- |
| **Administrador** | `admin@complexo.pt` | `admin123` | Gestão de recintos, aprovação de reservas e relatórios |
| **Sócio / Atleta** | `aluno@estudante.pt` | `pass123` | Criação de reservas, catálogo e cancelamento próprio |
| **Sócio / Atleta** | `joao@estudante.pt` | `pass123` | Criação de reservas e consulta de catálogo |
| **Sócio / Atleta** | `lara@estudante.pt` | `pass123` | Criação de reservas e consulta de catálogo |
