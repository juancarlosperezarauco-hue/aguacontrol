using AquaControl.Application;
using AquaControl.Domain;
using AquaControl.Infrastructure;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using NetTopologySuite.Geometries;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

if(args.Length!=2||args[0] is not ("--verify-data" or "--seed" or "--test"))throw new Exception("Uso: CampusDemo --verify-data|--seed|--test datos.json");
var raw=File.ReadAllText(args[1]);
var data=JsonSerializer.Deserialize<CampusData>(raw,new JsonSerializerOptions{PropertyNameCaseInsensitive=true})??throw new Exception("Datos requeridos.");
if(data.Points.Length!=10||!data.Points.Select(p=>p.Number).Order().SequenceEqual(Enumerable.Range(1,10)))throw new Exception("Se requieren exactamente diez puntos numerados, sin duplicados.");
if(data.Points.Any(p=>!double.IsFinite(p.Latitude)||!double.IsFinite(p.Longitude)||p.Latitude is < -17.780 or > -17.772||p.Longitude is < -63.200 or > -63.191))throw new Exception("Punto fuera del campus de demostración.");
var graph=new StreetGraph(data.Roads.Select(r=>new StreetLine(r.Coordinates.Select(p=>new Coordinate(p[0],p[1])).ToArray(),r.Oneway,r.Bridge,r.Tunnel,r.Highway is "footway" or "path" or "pedestrian" or "steps")).ToArray());
var first=data.Points[0];var start=new RoutePoint(0,first.Latitude,first.Longitude);
var plan=graph.Plan(start,data.Points.Select(p=>new RoutePoint(p.Number,p.Latitude,p.Longitude)).ToArray(),"A_PIE");
if(plan.Stops.Length!=10||plan.DistanceMeters is <=0 or >10000||!plan.IsOptimalOrder)throw new Exception("No se confirmó un recorrido peatonal óptimo para los diez puntos.");
Console.WriteLine($"PASS: diez puntos de referencia y {data.Roads.Length} vías OSM, recorrido a pie {plan.DistanceMeters:F0} m; orden exacto {plan.OptimizationMethod}. Ubicaciones sin validación física.");
if(args[0]=="--verify-data")return;
var connection=Environment.GetEnvironmentVariable("ConnectionStrings__Aqua")??throw new Exception("Conexión requerida.");
var database=new SqlConnectionStringBuilder(connection).InitialCatalog;
if(database!=(args[0]=="--test"?"AquaControlCampusTests":"AquaControlDemo"))throw new Exception("Solo se permite AquaControlDemo o la base exclusiva de pruebas; nunca el padrón principal.");
await using var db=new AquaDb(new DbContextOptionsBuilder<AquaDb>().UseSqlServer(connection,o=>o.UseNetTopologySuite()).Options);
var geo=new GeoReference(db);var service=new AquaService(db,null,geo);var security=new SecurityService(db,service);
if(args[0]=="--test"){await db.Database.EnsureCreatedAsync();await security.Seed("Test-"+Guid.NewGuid().ToString("N")+"9!");}
var owner=await db.Set<User>().SingleAsync(u=>u.Login=="aquadmin"&&u.Active);var actor=new Actor(owner.Id,await service.Permissions(owner.Id));actor.Require("security.manage");
var privateFolder=Environment.GetEnvironmentVariable("CAMPUS_PRIVATE")??"/private";Directory.CreateDirectory(privateFolder);
var credentialsPath=Path.Combine(privateFolder,"campus-accounts.json");
var credentials=File.Exists(credentialsPath)?JsonSerializer.Deserialize<List<Credential>>(File.ReadAllText(credentialsPath))!:[];
foreach(var (login,role,title) in new[]{("campus.lector",RolePolicy.Reader,"Lector"),("campus.tecnico",RolePolicy.Technician,"Técnico")}){
 var existing=await db.Set<User>().SingleOrDefaultAsync(u=>u.Login==login);var name="FICTICIO UAGRM "+title;
 if(existing!=null){if(existing.Name!=name)throw new Exception("La cuenta campus ya pertenece a otro usuario; no se modifica.");continue;}
 var credential=credentials.SingleOrDefault(c=>c.Login==login);
 if(credential==null){credential=new(login,"Aq9!"+Convert.ToHexString(RandomNumberGenerator.GetBytes(16)),role);credentials.Add(credential);File.WriteAllText(credentialsPath,JsonSerializer.Serialize(credentials,new JsonSerializerOptions{WriteIndented=true}));if(!OperatingSystem.IsWindows())File.SetUnixFileMode(credentialsPath,UnixFileMode.UserRead|UnixFileMode.UserWrite);}
 var roleId=await db.Set<Role>().Where(r=>r.Name==role&&r.Active).Select(r=>r.Id).SingleAsync();
 var user=await security.Create(actor,login,name,credential.Password,roleId,null);await security.ChangePassword(new(user.Id,await service.Permissions(user.Id)),credential.Password,credential.Password);
}
var hash=Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(raw)));var prefix="DEMO-UAGRM-";
var current=await db.Set<Connection>().Where(c=>c.Code.StartsWith(prefix)).ToListAsync();
if(current.Count==0){
 using var tx=await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);
 if(await db.Set<GeoImport>().AnyAsync(i=>(i.Layer=="roads"||i.Layer=="codes")&&i.Hash==hash))throw new Exception("Existe una carga incompleta; revisar sin borrar datos.");
 var roadImport=new GeoImport{Layer="roads",Hash=hash,Mode="APPEND",UserId=actor.Id,SourceFile="UAGRM OSM público; © OpenStreetMap contributors; ODbL 1.0",Count=data.Roads.Length,CompletedAt=DateTime.UtcNow};
 var pointImport=new GeoImport{Layer="codes",Hash=hash,Mode="DEMO",UserId=actor.Id,SourceFile="Diez medidores FICTICIOS UAGRM; ubicaciones de referencia no verificadas en campo",Count=10,Warnings=10,CompletedAt=DateTime.UtcNow};
 var sector=new Sector{Code="DEMO-UAGRM",Name="FICTICIO UAGRM - presentación, sin intervención física"};
 var tariff=new Tariff{Name="FICTICIO UAGRM - tarifa de práctica",FixedCharge=10,UnitPrice=2,Currency="BOB"};
 db.AddRange(roadImport,pointImport,sector,tariff);await db.SaveChangesAsync();
 var factory=new GeometryFactory(new PrecisionModel(),4326);
 for(int i=0;i<data.Roads.Length;i++){var road=data.Roads[i];db.Add(new Road{ImportId=roadImport.Id,Ordinal=i+1,OSMID=road.Id.ToString(),Nombre=road.Name,TipoVia=road.Highway,Geom=factory.CreateLineString(road.Coordinates.Select(p=>new Coordinate(p[0],p[1])).ToArray()),OriginalJson=JsonSerializer.Serialize(new{source="OpenStreetMap",demonstration=true,highway=road.Highway,oneway=road.Oneway,bridge=road.Bridge,tunnel=road.Tunnel})});}
 foreach(var point in data.Points){
  var code=prefix+point.Number.ToString("00");var address="UAGRM - "+point.Reference+". REFERENCIA NO VERIFICADA EN CAMPO; MEDIDOR FICTICIO.";
  var fixedCode=new FixedCode{ImportId=pointImport.Id,Ordinal=point.Number,CodFijo=9977000+point.Number,CodF_SIG=code,Nombre="FICTICIO UAGRM "+point.Label,Geom=factory.CreatePoint(new Coordinate(point.Longitude,point.Latitude)),Longitud=point.Longitude,Latitud=point.Latitude,OriginalJson=JsonSerializer.Serialize(new{demonstration=true,fieldVerified=false,point.Reference,source="ubicación ficticia sobre camino cartografiado OSM; no equipo físico"})};
  var client=new Client{Name="FICTICIO UAGRM "+point.Label,Address=address,Document="FICTICIO-UAGRM-"+point.Number};var account=new Account{Number=code};var meter=new Meter{Serial="UAGRM-MED-"+point.Number.ToString("00"),Model="FICTICIO - práctica académica"};
  db.AddRange(fixedCode,client,account,meter);await db.SaveChangesAsync();
  var conn=new Connection{Code=code,FixedCodeId=fixedCode.Id,SectorId=sector.Id,Address=address,Status="ACTIVA",Latitude=point.Latitude,Longitude=point.Longitude};db.Add(conn);await db.SaveChangesAsync();
  db.AddRange(new Contract{ClientId=client.Id,AccountId=account.Id,ConnectionId=conn.Id,TariffId=tariff.Id,Start=DateTime.UtcNow.AddDays(-1)},new MeterInstallation{ConnectionId=conn.Id,MeterId=meter.Id,InitialReading=100+point.Number*10,Start=DateTime.UtcNow.AddDays(-1)});
 }
 service.Audit(actor,"campus.cargar","DEMO-UAGRM","Diez medidores ficticios y caminos OSM. Sin posiciones GPS ni fotografías simuladas; sin intervención física.");await db.SaveChangesAsync();await tx.CommitAsync();
}else if(current.Count!=10)throw new Exception("Carga campus incompleta; revisar sin crear duplicados ni reiniciar operaciones.");
else Console.WriteLine("Se conserva la carga existente; no se reinician lecturas, trabajos ni contraseñas.");
var all=await db.Set<Connection>().Where(c=>c.Code.StartsWith(prefix)).OrderBy(c=>c.Code).ToListAsync();
var reader=await db.Set<User>().SingleAsync(u=>u.Login=="campus.lector"&&u.Active);var tech=await db.Set<User>().SingleAsync(u=>u.Login=="campus.tecnico"&&u.Active);
var network=new StreetNetwork(db);var routing=new RoutingService(db,service,network);var direct=new DirectRoutingService(db,service,routing,network,geo);
var path=await network.Plan(start,all.Select(c=>new RoutePoint(c.Id,c.Latitude,c.Longitude)).ToArray(),"A_PIE");
var eligible=JsonSerializer.SerializeToElement(await direct.Eligible(actor,"LECTURA",DateTime.UtcNow.ToString("yyyy-MM"),"UAGRM"));
if(eligible.GetProperty("items").GetArrayLength()==10){
 var type=await db.Set<WorkType>().SingleAsync(t=>t.Code=="LECTURA");
 var preview=await direct.Preview(actor,new(Guid.NewGuid(),reader.Id,actor.Id,type.Id,"LECTURA",all.Select(c=>c.Id).ToArray(),DateTime.UtcNow.AddHours(1),DateTime.UtcNow.ToString("yyyy-MM"),first.Latitude,first.Longitude,"A_PIE","FICTICIO UAGRM: práctica académica; tomar fotografía del punto, no intervenir servicios reales."));
 if(preview.Orders.Length!=10||eligible.GetProperty("items").GetArrayLength()!=10)throw new Exception("No se confirmó la asignación de los diez medidores nuevos.");
 Console.WriteLine("PASS: vista previa de asignación de los diez medidores al lector del campus; ninguna orden guardada.");
}
var report=new{database,createdAt=DateTime.UtcNow,points=all.Select(c=>new{c.Id,c.Code,c.Latitude,c.Longitude}),readerId=reader.Id,technicianId=tech.Id,walkingDistanceMeters=path.DistanceMeters,eligibleReadings=eligible.GetProperty("items").GetArrayLength(),fieldVerified=false,simulatedGps=false,simulatedPhotos=false,source=data.Source,attribution=data.Attribution};
File.WriteAllText(Path.Combine(privateFolder,"campus-report.json"),JsonSerializer.Serialize(report,new JsonSerializerOptions{WriteIndented=true}));
Console.WriteLine($"PASS: {all.Count} servicios con cliente, conexión, medidor e instalación. Senderos conectados; cuentas campus separadas para no mezclar recorridos con San Ignacio. No se crearon órdenes ni lecturas.");
record CampusData(string Version,string Description,string Source,string Attribution,CampusRoad[] Roads,CampusPoint[] Points);
record CampusRoad(long Id,string Name,string Highway,string Oneway,string Bridge,string Tunnel,double[][] Coordinates);
record CampusPoint(int Number,string Label,string Reference,double Longitude,double Latitude);
record Credential(string Login,string Password,string Role);
