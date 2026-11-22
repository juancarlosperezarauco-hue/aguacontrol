using AquaControl.Application;
using AquaControl.Domain;
using AquaControl.Infrastructure;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using NetTopologySuite.Geometries;
using NetTopologySuite.LinearReferencing;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

// This utility is explicitly invoked by an administrator, never during app startup.
var mode=args.SingleOrDefault()??throw new Exception("Indique --accounts o --demo.");
if(mode is not ("--accounts" or "--demo"))throw new Exception("Modo desconocido.");
var connection=Environment.GetEnvironmentVariable("ConnectionStrings__Aqua")??throw new Exception("Conexión requerida.");
var cs=new SqlConnectionStringBuilder(connection);
if(cs.InitialCatalog!=(mode=="--demo"?"AquaControlDemo":"AquaControlDev"))throw new Exception("Base no autorizada para este modo.");
var privateFolder=Environment.GetEnvironmentVariable("PRESENTATION_PRIVATE")??"/private";
var evidenceFolder=Environment.GetEnvironmentVariable("Storage__EvidencePath")??"/evidence";
Directory.CreateDirectory(privateFolder);
var credentialsPath=Path.Combine(privateFolder,mode=="--demo"?"presentation-demo.json":"presentation-main.json");
var credentials=File.Exists(credentialsPath)?JsonSerializer.Deserialize<List<Credential>>(File.ReadAllText(credentialsPath))!:new List<Credential>();
string Secret()=>"Aq9!"+Convert.ToBase64String(RandomNumberGenerator.GetBytes(18)).Replace('+','x').Replace('/','y');
void SaveCredentials(){File.WriteAllText(credentialsPath,JsonSerializer.Serialize(credentials,new JsonSerializerOptions{WriteIndented=true}));if(!OperatingSystem.IsWindows())File.SetUnixFileMode(credentialsPath,UnixFileMode.UserRead|UnixFileMode.UserWrite);}
Credential GetCredential(string login,string role,string name){var c=credentials.SingleOrDefault(c=>c.Login==login);if(c==null){c=new(login,Secret(),role,name);credentials.Add(c);SaveCredentials();}return c;}
var options=new DbContextOptionsBuilder<AquaDb>().UseSqlServer(connection,o=>o.UseNetTopologySuite()).Options;
await using var db=new AquaDb(options);
var geo=new GeoReference(db);var service=new AquaService(db,null,geo);var security=new SecurityService(db,service);
if(mode=="--demo"){
 await db.Database.EnsureCreatedAsync();
 var ownerCredential=GetCredential("aquadmin",RolePolicy.Owner,"FICTICIO Dueño de demostración");
 await security.Seed(ownerCredential.Password);
}
var owner=await db.Set<User>().SingleAsync(u=>u.Login=="aquadmin"&&u.Active);
var actor=new Actor(owner.Id,await service.Permissions(owner.Id));actor.Require("security.manage");
if(mode=="--demo"){owner.Name="FICTICIO Dueño de demostración";await db.SaveChangesAsync();}
var users=new Dictionary<string,Actor>();
foreach(var (role,suffix,title) in new[]{(RolePolicy.Admin,"admin","Administrador"),(RolePolicy.Supervisor,"supervisor","Supervisor"),(RolePolicy.Reader,"lector","Lector"),(RolePolicy.Technician,"tecnico","Técnico")}){
 var login="presentacion."+suffix;var credential=GetCredential(login,role,"FICTICIO PRESENTACION "+title);
 var existing=await db.Set<User>().SingleOrDefaultAsync(u=>u.Login==login);
 if(existing==null){
  var rid=await db.Set<Role>().Where(r=>r.Name==role&&r.Active).Select(r=>r.Id).SingleAsync();
  existing=await security.Create(actor,login,credential.Name,credential.Password,rid,null);
  if(mode=="--demo")await security.ChangePassword(new(existing.Id,await service.Permissions(existing.Id)),credential.Password,credential.Password);
 }else if(existing.Name!=credential.Name)throw new Exception("El login de presentación ya pertenece a otra cuenta; no se modifica.");
 users[role]=new(existing.Id,await service.Permissions(existing.Id));
}
Console.WriteLine("Cuentas preparadas; las contraseñas permanecen exclusivamente en el archivo privado.");
if(mode=="--accounts")return;
var reportPath=Path.Combine(privateFolder,"presentation-report.json");
if(File.Exists(reportPath)){Console.WriteLine("Demostración existente conservada. No se reinician trabajos ni contraseñas.");return;}
if(await db.Set<Client>().AnyAsync())throw new Exception("La base demo contiene operaciones incompletas; revisar antes de continuar. No se borra información.");

string Hash(string value)=>Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(value)));
var sourceCs=new SqlConnectionStringBuilder(connection){InitialCatalog="AquaControlDev"};
await using var source=new AquaDb(new DbContextOptionsBuilder<AquaDb>().UseSqlServer(sourceCs.ConnectionString,o=>o.UseNetTopologySuite()).Options);
var imports=new Dictionary<string,int>();
foreach(var layer in new[]{"blocks","lots","roads","codes"}){
 var import=new GeoImport{Layer=layer,Hash=Hash("PRESENTACION_20261122_"+layer),SourceFile="DEMOSTRACION geometrías institucionales; sin padrón personal",Mode="DEMO",UserId=owner.Id};
 db.Add(import);await db.SaveChangesAsync();imports[layer]=import.Id;
}
var blocks=await source.Set<Block>().AsNoTracking().ToListAsync();
var blockCopies=blocks.Select((b,i)=>new Block{IdOrigen=b.IdOrigen,UV_MZA=b.UV_MZA,UV=b.UV,MZA=b.MZA,Geom=b.Geom,ImportId=imports["blocks"],Ordinal=i+1,OriginalJson="{\"demonstration\":true}"}).ToArray();
db.AddRange(blockCopies);await db.SaveChangesAsync();
var blockIds=blocks.Select((b,i)=>(b.Id,Destination:blockCopies[i].Id)).ToDictionary(x=>x.Id,x=>x.Destination);
var lots=await source.Set<Lot>().AsNoTracking().ToListAsync();
for(int offset=0;offset<lots.Count;offset+=500){
 db.AddRange(lots.Skip(offset).Take(500).Select((l,i)=>new Lot{IdOrigen=l.IdOrigen,NroLote=l.NroLote,IdManzana=l.IdManzana.HasValue&&blockIds.TryGetValue(l.IdManzana.Value,out var id)?id:null,Geom=l.Geom,ImportId=imports["lots"],Ordinal=offset+i+1,OriginalJson="{\"demonstration\":true}"}));
 await db.SaveChangesAsync();
}
Console.WriteLine($"Cartografía de contexto: {blocks.Count} manzanas y {lots.Count} lotes; sin clientes personales.");
string Tag(string json,string key){try{using var j=JsonDocument.Parse(json);return j.RootElement.TryGetProperty(key,out var t)?t.ToString():"0";}catch{return "0";}}
var roads=await source.Set<Road>().AsNoTracking().Where(r=>r.Geom!=null).ToListAsync();
db.AddRange(roads.Select((r,i)=>new Road{OBJECTID=r.OBJECTID,Nombre=r.Nombre,TipoVia=r.TipoVia,OSMID=r.OSMID,Geom=r.Geom,ImportId=imports["roads"],Ordinal=i+1,OriginalJson=JsonSerializer.Serialize(new{demonstration=true,oneway=Tag(r.OriginalJson,"oneway"),bridge=Tag(r.OriginalJson,"bridge"),tunnel=Tag(r.OriginalJson,"tunnel")})}));
await db.SaveChangesAsync();
IEnumerable<LineString> Lines(Geometry g){if(g is LineString l)yield return l;else if(g is GeometryCollection c)for(int i=0;i<c.NumGeometries;i++)foreach(var part in Lines(c.GetGeometryN(i)))yield return part;}
var line=roads.SelectMany(r=>Lines(r.Geom!)).Where(l=>l.Length>.0015&&l.IsValid).OrderBy(l=>Math.Pow(l.Centroid.X+60.96,2)+Math.Pow(l.Centroid.Y+16.38,2)).First();
var indexed=new LengthIndexedLine(line);
var start=indexed.ExtractPoint(indexed.StartIndex+line.Length*.03);
var factory=new GeometryFactory(new PrecisionModel(),4326);
var tariff=new Tariff{Name="FICTICIO PRESENTACION cargo 10 y precio 2 BOB por m3",FixedCharge=10,UnitPrice=2,Currency="BOB"};
var sector=new Sector{Code="DEMO-PRES",Name="FICTICIO PRESENTACION NO OPERAR SERVICIOS REALES"};
db.AddRange(tariff,sector);await db.SaveChangesAsync();
var fixtures=new List<Fixture>();
for(int i=0;i<9;i++){
 var position=indexed.ExtractPoint(indexed.StartIndex+line.Length*(.12+i*.085));
 var code=new FixedCode{ImportId=imports["codes"],Ordinal=i+1,CodFijo=9988001+i,CodF_SIG="DEMO-PRES-"+(i+1).ToString("00"),Nombre="FICTICIO PRESENTACION "+(i+1).ToString("00"),Geom=factory.CreatePoint(position),Longitud=position.X,Latitud=position.Y,OriginalJson="{\"demonstration\":true,\"noPhysicalAction\":true}"};
 db.Add(code);await db.SaveChangesAsync();
 var client=new Client{Name=code.Nombre,Address="UBICACION SIMULADA sobre geometría vial para exposición",Document="FICTICIO-PRES-"+(i+1)};
 var account=new Account{Number="DEMO-PRES-AB-"+(i+1).ToString("00")};var meter=new Meter{Serial="DEMO-PRES-MED-"+(i+1).ToString("00"),Model="SIMULADO NO EQUIPO FISICO"};
 var conn=new Connection{Code="DEMO-PRES-CNX-"+(i+1).ToString("00"),FixedCodeId=code.Id,SectorId=sector.Id,Latitude=position.Y,Longitude=position.X,Status=i is 4 or 5?"CORTADA":i==7?"PENDIENTE_INSTALACION":"ACTIVA",Address=client.Address};
 db.AddRange(client,account,meter,conn);await db.SaveChangesAsync();
 var contract=new Contract{ClientId=client.Id,AccountId=account.Id,ConnectionId=conn.Id,TariffId=tariff.Id,Start=DateTime.UtcNow.AddMonths(-2)};
 db.Add(contract);MeterInstallation? installation=null;
 if(i!=7){installation=new MeterInstallation{ConnectionId=conn.Id,MeterId=meter.Id,InitialReading=100+i*10,Start=DateTime.UtcNow.AddMonths(-2)};db.Add(installation);}
 await db.SaveChangesAsync();fixtures.Add(new(contract,conn,meter,installation));
}
await db.Database.ExecuteSqlRawAsync("""
CREATE SPATIAL INDEX SIX_Manzanas_Geom ON dbo.Manzanas(Geom) USING GEOMETRY_AUTO_GRID WITH(BOUNDING_BOX=(-61.1,-16.5,-60.8,-16.2));
CREATE SPATIAL INDEX SIX_Lotes_Geom ON dbo.Lotes(Geom) USING GEOMETRY_AUTO_GRID WITH(BOUNDING_BOX=(-61.1,-16.5,-60.8,-16.2));
CREATE SPATIAL INDEX SIX_Vias_Geom ON dbo.Vias(Geom) USING GEOMETRY_AUTO_GRID WITH(BOUNDING_BOX=(-61.1,-16.5,-60.8,-16.2));
CREATE SPATIAL INDEX SIX_CodigosFijos_Geom ON dbo.CodigosFijos(Geom) USING GEOMETRY_AUTO_GRID WITH(BOUNDING_BOX=(-61.1,-16.5,-60.8,-16.2));
""");
var net=new StreetNetwork(db);var routing=new RoutingService(db,service,net);var direct=new DirectRoutingService(db,service,routing,net,geo);
var supervisor=users[RolePolicy.Supervisor];var reader=users[RolePolicy.Reader];var technician=users[RolePolicy.Technician];
var period=DateTime.UtcNow.ToString("yyyy-MM");
async Task<FieldRoute> Route(string kind,int[] connections,Actor oper){
 var type=await db.Set<WorkType>().SingleAsync(t=>kind=="LECTURA"?t.Code=="LECTURA":t.Effect==kind);
 var request=new DirectRouteRequest(Guid.NewGuid(),oper.Id,supervisor.Id,type.Id,kind,connections,DateTime.UtcNow,period,start.Y,start.X,"A_PIE","FICTICIO PRESENTACION. SIMULACION ACADEMICA; NO INTERVENIR SERVICIOS REALES.");
 var preview=await direct.Preview(supervisor,request);return await direct.Save(supervisor,new(request,preview.PreviewHash));
}
async Task Transition(Actor oper,int id,string state){var o=await service.Get<WorkOrder>(id);await service.Transition(oper,id,new(state,"FICTICIO PRESENTACION simulación verificada",Convert.ToBase64String(o.Version)));}
async Task Start(Actor oper,int id){await Transition(oper,id,"EN_CAMINO");await Transition(oper,id,"EN_EJECUCION");}
var template=File.ReadAllBytes(Environment.GetEnvironmentVariable("PRESENTATION_IMAGE")??"/tools/FICTICIO-evidencia.png");
Directory.CreateDirectory(evidenceFolder);
async Task<Evidence> Evidence(Actor oper,int orderId,int? activity){
 var key=Guid.NewGuid().ToString("N")+".png";File.WriteAllBytes(Path.Combine(evidenceFolder,key),template);
 var e=new Evidence{OrderId=orderId,ActivityId=activity,FileName="FICTICIO-evidencia-simulada.png",StorageKey=key,ContentType="image/png",Hash=Convert.ToHexString(SHA256.HashData(template)),Size=template.Length};
 await service.AddEvidence(oper,e);return e;
}
async Task Finish(Actor oper,int id,Fixture fixture,decimal reading){
 var o=await service.Get<WorkOrder>(id);if(o.Status=="ASIGNADA")await Start(oper,id);
 foreach(var activity in await db.Set<OrderActivity>().Where(x=>x.OrderId==id).ToListAsync()){
  await service.Activity(oper,id,activity.Id,true,"FICTICIO resultado de simulación académica",Convert.ToBase64String(activity.Version));
  if(activity.EvidenceRequired)await Evidence(oper,id,activity.Id);
 }
 var photo=await Evidence(oper,id,null);var shift=await service.StartShift(oper);o=await service.Get<WorkOrder>(id);
 for(int i=0;i<3;i++)await service.PublishPosition(oper,new(shift.Id,o.Latitude,o.Longitude,8,DateTime.UtcNow.AddSeconds(-30+i*15)));
 var current=await service.Get<FieldShift>(shift.Id);
 await service.Visit(oper,id,new(Guid.NewGuid(),shift.Id,"REALIZADO","FICTICIO GPS E IMAGEN SIMULADOS; no visita física",fixture.Meter.Serial,reading,photo.Id,o.Latitude,o.Longitude,8,current.CapturedAt!.Value,Convert.ToBase64String(o.Version)));
 if(o.Effect=="CORTE"){o=await service.Get<WorkOrder>(id);await service.AuthorizeCut(oper,id,Convert.ToBase64String(o.Version));}
 if(o.Effect is "CORTE" or "RECONEXION"){o=await service.Get<WorkOrder>(id);await service.RecordEffect(oper,id,Convert.ToBase64String(o.Version));}
 await Transition(oper,id,"FINALIZADA");await Transition(supervisor,id,"VERIFICADA");await Transition(supervisor,id,"CERRADA");await service.EndShift(oper,shift.Id);
}
var readingRoute=await Route("LECTURA",fixtures.Take(3).Select(f=>f.Connection.Id).ToArray(),reader);
var readingStop=await db.Set<RouteStop>().Where(s=>s.RouteId==readingRoute.Id).OrderBy(s=>s.Sequence).FirstAsync();
var readingOrder=await service.Get<WorkOrder>(readingStop.OrderId);var readFixture=fixtures.Single(f=>f.Connection.Id==readingOrder.ConnectionId);
await Start(reader,readingOrder.Id);
var reading=await service.AddReading(reader,new(readFixture.Installation!.Id,period,readFixture.Installation.InitialReading+5,false,"FICTICIO consumo de presentación"));
var invoice=await service.Bill(reader,new(readFixture.Contract.Id,reading.Id,DateTime.UtcNow.AddDays(15)));
if(invoice.Consumption!=5||invoice.Total!=20)throw new Exception("Cálculo de recibo inesperado.");
await Finish(reader,readingOrder.Id,readFixture,reading.Value);
var policy=new CollectionPolicy{Enabled=true,Threshold=1,OverdueDays=0,NoticeDays=0};db.Add(policy);
db.Add(new Invoice{Number="FICTICIO-PRES-DEUDA",ContractId=fixtures[8].Contract.Id,Period=DateTime.UtcNow.AddMonths(-1).ToString("yyyy-MM"),DueAt=DateTime.UtcNow.AddDays(-3),Total=50,HolderName="FICTICIO PRESENTACION"});await db.SaveChangesAsync();
await service.CreateNotice(supervisor,fixtures[8].Contract.Id);
var cutRoute=await Route("CORTE",[fixtures[8].Connection.Id],technician);var cutOrder=(await db.Set<RouteStop>().SingleAsync(s=>s.RouteId==cutRoute.Id)).OrderId;
await Finish(technician,cutOrder,fixtures[8],185);
if((await service.Get<Connection>(fixtures[8].Connection.Id)).Status!="CORTADA")throw new Exception("Corte no aplicado.");
var reconnect=await Route("RECONEXION",[fixtures[8].Connection.Id],technician);var reconnectOrder=(await db.Set<RouteStop>().SingleAsync(s=>s.RouteId==reconnect.Id)).OrderId;
await Finish(technician,reconnectOrder,fixtures[8],185);
if((await service.Get<Connection>(fixtures[8].Connection.Id)).Status!="ACTIVA")throw new Exception("Reconexión no aplicada.");
var technicalRoute=await Route("RECONEXION",[fixtures[4].Connection.Id,fixtures[5].Connection.Id],technician);
var maintenanceType=await db.Set<WorkType>().SingleAsync(t=>t.Code=="MANTENIMIENTO");
var maintenance=await service.CreateOrder(supervisor,new(maintenanceType.Id,fixtures[6].Contract.Id,fixtures[6].Connection.Id,supervisor.Id,"NORMAL",DateTime.UtcNow,fixtures[6].Connection.Longitude,fixtures[6].Connection.Latitude,"FICTICIO PRESENTACION mantenimiento de ejemplo; no intervención real",null));
await service.Assign(supervisor,maintenance.Id,new(technician.Id,"FICTICIO PRESENTACION",Convert.ToBase64String(maintenance.Version)));
var report=new{createdAt=DateTime.UtcNow,environment="DEMOSTRACION",database="AquaControlDemo",simulatedGps=true,simulatedEvidence=true,hardwareTested=false,fixtures=fixtures.Count,readingRoute=readingRoute.Id,technicalRoute=technicalRoute.Id,consumption=invoice.Consumption,total=invoice.Total,invoice=invoice.Number,completedOrders=new[]{readingOrder.Id,cutOrder,reconnectOrder},maintenanceOrder=maintenance.Id,clients=fixtures.Select(f=>new{f.Connection.Code,f.Meter.Serial,installationId=f.Installation?.Id,initialReading=f.Installation?.InitialReading}),geo=new{blocks=blocks.Count,lots=lots.Count,roads=roads.Count}};
File.WriteAllText(reportPath,JsonSerializer.Serialize(report,new JsonSerializerOptions{WriteIndented=true}));
if(!OperatingSystem.IsWindows())File.SetUnixFileMode(reportPath,UnixFileMode.UserRead|UnixFileMode.UserWrite);
Console.WriteLine("PASS: ruta vial, lectura y recibo 5 m3 / 20 BOB, fotos y GPS ficticios, corte, reconexión, verificación y cierre.");
Console.WriteLine("Listos: ruta de lectura pendiente, ruta técnica pendiente y mantenimiento asignado. El padrón principal no se modificó.");
record Credential(string Login,string Password,string Role,string Name);
record Fixture(Contract Contract,Connection Connection,Meter Meter,MeterInstallation? Installation);
