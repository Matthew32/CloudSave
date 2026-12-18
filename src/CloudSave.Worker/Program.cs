using CloudSave.Core.Configuration;
using CloudSave.Core.Services;
using CloudSave.Core.Sync;
using CloudSave.Worker;

// Servicio en segundo plano de CloudSave.
//   CloudSave.Worker          → se queda vigilando (systemd --user, ver deploy/linux)
//   CloudSave.Worker --once   → sincroniza todos los juegos una vez y termina

var once = args.Contains("--once");
var builder = Host.CreateApplicationBuilder(args.Where(a => a != "--once").ToArray());

// Con systemd: notifica "listo" (Type=notify) y formatea el log para journald
builder.Services.AddSystemd();

var options = CloudSaveOptions.Load();
builder.Services.AddSingleton(options);
builder.Services.AddSingleton(options.Worker);
// Sin navegador: el servicio usa la sesión que se inició desde la interfaz
builder.Services.AddSingleton(new GoogleDriveService(options.Google, allowInteractiveLogin: false));
builder.Services.AddSingleton<SyncStateStore>();
builder.Services.AddSingleton<SyncStatusStore>();
builder.Services.AddSingleton(sp => new GameService(
    sp.GetRequiredService<GoogleDriveService>(), options.Google,
    syncState: sp.GetRequiredService<SyncStateStore>(), syncStatus: sp.GetRequiredService<SyncStatusStore>()));
builder.Services.AddSingleton(sp => new SaveSyncService(
    new DriveSaveRemote(sp.GetRequiredService<GoogleDriveService>()),
    sp.GetRequiredService<SyncStateStore>(), options.Sync)
{
    Status = sp.GetRequiredService<SyncStatusStore>(),
    Source = "worker",
    // Si la interfaz está sincronizando (o esperando a que resuelvas un conflicto),
    // el servicio no espera: lo reintenta en la siguiente vuelta.
    LockTimeout = TimeSpan.FromSeconds(5),
});
builder.Services.AddSingleton(new SyncWorkerSettings(RunOnce: once));
builder.Services.AddHostedService<SyncWorker>();

var host = builder.Build();
await host.Services.GetRequiredService<GameService>().InitializeAsync();
await host.RunAsync();
