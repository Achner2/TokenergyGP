using Microsoft.Extensions.Options;
using Serilog;
using StackExchange.Redis;
using TokenergyEpmApi.Config;
using TokenergyEpmApi.Models.Dto.Kafka;
using TokenergyEpmApi.Models.Repository;
using TokenergyEpmApi.Models.Repository.TokenergyEpmApi.Repositories;
using TokenergyEpmApi.Services.Abstractions;
using TokenergyEpmApi.Services.Data;
using TokenergyEpmApi.Services.Domain;
using TokenergyEpmApi.Services.Infrastructure;
using TokenergyEpmApi.Utils;

var builder = WebApplication.CreateBuilder(args);







// 𒄬 Configuración de logging con Serilog
Log.Logger = new LoggerConfiguration()
    .ReadFrom.Configuration(builder.Configuration)
    .CreateLogger();
builder.Host.UseSerilog();








// 𒄬 Configuración de opciones desde appsettings.json
builder.Services.Configure<DbOptions>(builder.Configuration.GetSection("Db"));
builder.Services.Configure<TokenergyOptions>(builder.Configuration.GetSection("Tokenergy"));
builder.Services.Configure<CommsOptions>(builder.Configuration.GetSection("Comms"));
builder.Services.Configure<KafkaOptions>(builder.Configuration.GetSection("Kafka"));








// 𒄬 Registro del repositorio de HSM
builder.Services.AddScoped<IHsmRepository>(provider =>
{
    var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");
    var logger = provider.GetRequiredService<ILogger<HsmRepository>>();
    return new HsmRepository(connectionString, logger);
});








// 𒄬 Registro de Redis como singleton
builder.Services.AddSingleton<IConnectionMultiplexer>(sp =>
{
    var connectionString = builder.Configuration.GetConnectionString("Redis") ?? "localhost:2009";
    var options = ConfigurationOptions.Parse(connectionString);
    options.AbortOnConnectFail = false;
    options.ConnectTimeout = 10000;
    options.SyncTimeout = 5000;
    return ConnectionMultiplexer.Connect(options);
});








// 𒄬 Configuración de health checks
builder.Services.AddHealthChecks()
    .AddSqlServer(builder.Configuration.GetSection("Db")["ConnectionString"]!);








// 𒄬 Inyección de connectionString como servicio
builder.Services.AddScoped(sp =>
{
    var configuration = sp.GetRequiredService<IConfiguration>();
    var connectionString = configuration.GetConnectionString("DefaultConnection");
    if (string.IsNullOrEmpty(connectionString))
    {
        throw new InvalidOperationException("Connection string 'DefaultConnection' not found in configuration.");
    }
    return connectionString;
});








// 𒄬 Registro de TokenService y sus dependencias
builder.Services.AddScoped<ITokenService>(provider =>
{
    var logger = provider.GetRequiredService<ILogger<TokenService>>();
    var commsService = provider.GetRequiredService<ICommsService>();
    var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");
    var loggerFactory = provider.GetRequiredService<ILoggerFactory>();
    var hsmRepository = provider.GetRequiredService<IHsmRepository>();
    var redisHsmService = provider.GetRequiredService<RedisHsmService>();
    var kafkaProducerService = provider.GetRequiredService<KafkaProducerService>();
    return new TokenService(logger, commsService, connectionString, loggerFactory, hsmRepository, redisHsmService, kafkaProducerService);
});








// 𒄬 Registro de servicios adicionales y singletons
builder.Services.AddScoped<IDefaultsProvider, DefaultsProvider>();
builder.Services.AddSingleton<RedisHsmService>();
builder.Services.AddScoped<IMeterParamRepository, MeterParamRepository>();
builder.Services.AddScoped<IDataRepository, SqlRepository>();
builder.Services.AddSingleton<TcpConnectionPool>();
builder.Services.AddSingleton<IPersistentTcpPool>(sp => sp.GetRequiredService<TcpConnectionPool>());
builder.Services.AddHostedService(sp => sp.GetRequiredService<TcpConnectionPool>());








// 𒄬 Registro de CommsService
builder.Services.AddScoped<ICommsService>(provider =>
{
    var logger = provider.GetRequiredService<ILogger<CommsService>>();
    var redisHsmService = provider.GetRequiredService<RedisHsmService>();
    var connectionString = provider.GetRequiredService<string>();

    return new CommsService(logger, redisHsmService, connectionString);
});








// 𒄬 Registro de repositorios y servicios de infraestructura
builder.Services.AddSingleton<IHsmAssignmentRepository, SqlHsmAssignmentRepository>();
builder.Services.AddHostedService<BoxMonitorService>();
builder.Services.AddSingleton<KafkaProducerService>();








// 𒄬 Configuración de controllers y Swagger
builder.Services.AddControllers().AddJsonOptions(o =>
{
    o.JsonSerializerOptions.TypeInfoResolverChain.Add(AppJsonContext.Default);
});
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var app = builder.Build();








// 𒄬 Middleware y configuración del entorno
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}








app.UseHttpsRedirection();
app.MapHealthChecks("/health");
app.MapControllers();

app.Run();
