using AssetFlow.Application.Common.Security;
using AssetFlow.Application.Common.Settings;
using AssetFlow.Application.Identity.UseCases;
using AssetFlow.Application.Inventory.UseCases;
using AssetFlow.Application.Notifications.UseCases;
using AssetFlow.Application.Reservations.UseCases;
using AssetFlow.Application.Lending.UseCases;
using AssetFlow.Domain.Identity;
using AssetFlow.Domain.Inventory;
using AssetFlow.Domain.Lending;

namespace AssetFlow.Application.Tests.Support;

/// <summary>Un espace de travail de test avec son administrateur, son gestionnaire et un collaborateur.</summary>
public sealed record Tenant(Guid OrganizationId, CurrentUser Admin, CurrentUser Manager, CurrentUser Member);

/// <summary>Assemble les use cases sur des fakes en mémoire. Chaque test dispose de son propre monde.</summary>
public sealed class TestWorld
{
    public static readonly DateTimeOffset Start = new(2026, 10, 28, 9, 0, 0, TimeSpan.Zero);

    private readonly FakeStore _store = new();
    private readonly FakeClock _clock = new(Start);
    private readonly FakeUnitOfWork _unitOfWork = new();
    private readonly FakePasswordHasher _hasher = new();
    private readonly FakeSessionTokens _tokens = new();
    private readonly SessionSettings _sessionSettings = new(TimeSpan.FromHours(12));

    private readonly FakeUserRepository _users;
    private readonly FakeOrganizationRepository _organizations;
    private readonly FakeSessionRepository _sessions;
    private readonly FakeMemberQueries _members;
    private readonly FakeAssetRepository _assets;
    private readonly FakeAssetQueries _assetQueries;
    private readonly FakeLoanRepository _loans;
    private readonly FakeLoanQueries _loanQueries;
    private readonly FakeReservationRepository _reservations;
    private readonly FakeReservationQueries _reservationQueries;
    private readonly FakeNotificationRepository _notifications;
    private readonly FakeNotificationQueries _notificationQueries;
    private readonly FakeQrRenderer _qrRenderer = new();
    private readonly AppSettings _appSettings = new("https://assetflow.test");

    public TestWorld()
    {
        _users = new FakeUserRepository(_store);
        _organizations = new FakeOrganizationRepository(_store);
        _sessions = new FakeSessionRepository(_store);
        _members = new FakeMemberQueries(_store);
        _assets = new FakeAssetRepository(_store);
        _assetQueries = new FakeAssetQueries(_store);
        _loans = new FakeLoanRepository(_store);
        _loanQueries = new FakeLoanQueries(_store);
        _reservations = new FakeReservationRepository(_store);
        _reservationQueries = new FakeReservationQueries(_store);
        _notifications = new FakeNotificationRepository(_store);
        _notificationQueries = new FakeNotificationQueries(_store);

        Register = new RegisterWorkspaceUseCase(_users, _organizations, _sessions, _hasher, _tokens, _unitOfWork, _clock, _sessionSettings);
        SignIn = new SignInUseCase(_users, _organizations, _sessions, _hasher, _tokens, _unitOfWork, _clock, _sessionSettings);
        SignOut = new SignOutUseCase(_sessions, _tokens);
        ResolveSession = new ResolveSessionUseCase(_sessions, _organizations, _tokens, _clock);
        GetProfile = new GetProfileUseCase(_users, _organizations);
        ListMembers = new ListMembersUseCase(_members);
        CreateMember = new CreateMemberUseCase(_users, _organizations, _hasher, _unitOfWork, _clock);
        ChangeMemberRole = new ChangeMemberRoleUseCase(_organizations, _members, _unitOfWork);

        CreateAsset = new CreateAssetUseCase(_assets, _assetQueries, _unitOfWork, _clock);
        UpdateAsset = new UpdateAssetUseCase(_assets, _assetQueries, _unitOfWork, _clock);
        ArchiveAsset = new ArchiveAssetUseCase(_assets, _loans, _reservations, _assetQueries, _unitOfWork, _clock);
        GetAsset = new GetAssetUseCase(_assetQueries, _clock);
        ListAssets = new ListAssetsUseCase(_assetQueries, _clock);

        LendAsset = new LendAssetUseCase(_assets, _loans, _reservations, _members, _notifications, _loanQueries, _unitOfWork, _clock);
        ReturnLoan = new ReturnLoanUseCase(_loans, _loanQueries, _unitOfWork, _clock);
        ListLoans = new ListLoansUseCase(_loanQueries, _clock);
        ListMyLoans = new ListMyLoansUseCase(_loanQueries, _clock);

        CreateReservation = new CreateReservationUseCase(_assets, _members, _reservations, _notifications, _reservationQueries, _unitOfWork, _clock);
        CancelReservation = new CancelReservationUseCase(_reservations, _assets, _notifications, _reservationQueries, _unitOfWork, _clock);
        ListReservations = new ListReservationsUseCase(_reservationQueries, _clock);
        ListMyReservations = new ListMyReservationsUseCase(_reservationQueries, _clock);

        ListNotifications = new ListNotificationsUseCase(_notificationQueries);
        CountUnreadNotifications = new CountUnreadNotificationsUseCase(_notificationQueries);
        MarkNotificationRead = new MarkNotificationReadUseCase(_notifications, _unitOfWork, _clock);
        MarkAllNotificationsRead = new MarkAllNotificationsReadUseCase(_notifications, _clock);
        GenerateDueNotifications = new GenerateDueNotificationsUseCase(DueSource, _notifications, _clock);

        GetAssetQr = new GetAssetQrUseCase(_assetQueries, _qrRenderer, _appSettings, _clock);
    }

    public RegisterWorkspaceUseCase Register { get; }

    public SignInUseCase SignIn { get; }

    public SignOutUseCase SignOut { get; }

    public ResolveSessionUseCase ResolveSession { get; }

    public GetProfileUseCase GetProfile { get; }

    public ListMembersUseCase ListMembers { get; }

    public CreateMemberUseCase CreateMember { get; }

    public ChangeMemberRoleUseCase ChangeMemberRole { get; }

    public CreateAssetUseCase CreateAsset { get; }

    public UpdateAssetUseCase UpdateAsset { get; }

    public ArchiveAssetUseCase ArchiveAsset { get; }

    public GetAssetUseCase GetAsset { get; }

    public ListAssetsUseCase ListAssets { get; }

    public LendAssetUseCase LendAsset { get; }

    public ReturnLoanUseCase ReturnLoan { get; }

    public ListLoansUseCase ListLoans { get; }

    public ListMyLoansUseCase ListMyLoans { get; }

    public CreateReservationUseCase CreateReservation { get; }

    public CancelReservationUseCase CancelReservation { get; }

    public ListReservationsUseCase ListReservations { get; }

    public ListMyReservationsUseCase ListMyReservations { get; }

    public ListNotificationsUseCase ListNotifications { get; }

    public CountUnreadNotificationsUseCase CountUnreadNotifications { get; }

    public MarkNotificationReadUseCase MarkNotificationRead { get; }

    public MarkAllNotificationsReadUseCase MarkAllNotificationsRead { get; }

    public GenerateDueNotificationsUseCase GenerateDueNotifications { get; }

    public GetAssetQrUseCase GetAssetQr { get; }

    public FakeDueNotificationSource DueSource { get; } = new();

    public FakeClock Clock => _clock;

    public FakeStore Store => _store;

    public Tenant AddTenant(string workspaceName)
    {
        var organization = new Organization(Guid.CreateVersion7(), WorkspaceName.Create(workspaceName), _clock.UtcNow);
        _store.Organizations[organization.Id] = organization;

        var admin = AddPerson(organization.Id, Role.Admin);
        var manager = AddPerson(organization.Id, Role.Manager);
        var member = AddPerson(organization.Id, Role.Member);

        return new Tenant(organization.Id, admin, manager, member);
    }

    /// <summary>Ajoute une personne à un espace existant (collaborateur supplémentaire, par exemple).</summary>
    public CurrentUser AddPerson(Guid organizationId, Role role)
    {
        var userId = Guid.CreateVersion7();
        _store.Users[userId] = new User(
            userId,
            Email.Create($"{role.ToString().ToLowerInvariant()}-{userId:N}@test.local"),
            DisplayName.Create(role.ToString()),
            new FakePasswordHasher().Hash("mot-de-passe-de-test"),
            _clock.UtcNow);

        _store.Organizations[organizationId].AddMember(userId, role, _clock.UtcNow);
        return new CurrentUser(userId, organizationId, role);
    }

    public Asset AddAsset(Tenant tenant, string inventoryCode, bool archived = false)
    {
        var asset = Asset.Register(
            Guid.CreateVersion7(),
            tenant.OrganizationId,
            InventoryCode.Create(inventoryCode),
            AssetName.Create($"Actif {inventoryCode}"),
            category: null,
            serialNumber: null,
            _clock.UtcNow.AddDays(-30));

        if (archived)
        {
            asset.Archive(isOnLoan: false, _clock.UtcNow.AddDays(-1));
        }

        _store.Assets[asset.Id] = asset;
        return asset;
    }

    public Loan AddLoan(Tenant tenant, Asset asset, Guid borrowerId, DateTimeOffset? dueAt, DateTimeOffset? checkedOutAt = null)
    {
        var loan = Loan.Start(
            Guid.CreateVersion7(),
            tenant.OrganizationId,
            asset.Id,
            borrowerId,
            tenant.Manager.UserId,
            dueAt,
            checkedOutAt ?? _clock.UtcNow);

        _store.Loans[loan.Id] = loan;
        return loan;
    }
}
