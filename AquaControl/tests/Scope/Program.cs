using AquaControl.Application;
using AquaControl.Domain;
using AquaControl.Infrastructure;
using Microsoft.EntityFrameworkCore;
using NetTopologySuite.Geometries;
using System.Text.Json;
int count=0;
void Check(bool result,string label){if(!result)throw new Exception("FAIL: "+label);Console.WriteLine("PASS: "+label);count++;}
void Reject(Action action,string label){try{action();}catch(BusinessException){Check(true,label);return;}throw new Exception("FAIL: "+label);}
StreetLine Line(params double[][] coords)=>new(coords.Select(c=>new Coordinate(c[0],c[1])).ToArray());
var u=new StreetGraph([Line([0,0],[0,.001],[.001,.001],[.001,0])]);
var plan=u.Plan(new(0,0,0),[new(1,0,.001)],"VEHICULO");
Check(plan.DistanceMeters>330&&plan.Path.Length==4,"Ruta en U respeta calles y no atraviesa la manzana");
var edge=new StreetGraph([Line([0,0],[.001,0])]);
var snapped=edge.Plan(new(0,0,.0002),[new(1,0,.0008)],"VEHICULO");
Check(snapped.DistanceMeters is >66 and <68,"Origen y destino se insertan en el mismo segmento sin rodeo por extremos");
var directed=new StreetGraph([Line([0,0],[.001,0]) with{OneWay="1"}]);
Reject(()=>directed.Plan(new(0,0,.001),[new(1,0,0)],"VEHICULO"),"Respeta sentido único vehicular");
Check(directed.Plan(new(0,0,.001),[new(1,0,0)],"A_PIE").DistanceMeters>100,"Modo a pie admite recorrido inverso");
var intersection=new StreetGraph([Line([0,0],[.001,0]),Line([.0005,-.001],[.0005,.001])]);
Check(intersection.Plan(new(0,0,0),[new(1,.001,.0005)],"VEHICULO").DistanceMeters is >160 and <170,"Noda intersecciones interiores de las vías");
var disconnected=new StreetGraph([Line([0,0],[.001,0]),Line([.003,0],[.004,0])]);
Reject(()=>disconnected.Plan(new(0,0,0),[new(1,0,.004)],"VEHICULO"),"Red desconectada no se une con una línea ficticia");
Reject(()=>edge.Plan(new(0,0,0),[new(1,.01,.01)],"VEHICULO"),"Rechaza medidor alejado de la vía más de 150 metros");
var bridge=new StreetGraph([Line([0,0],[.001,0]) with{Bridge="1"},Line([.0005,-.001],[.0005,.001])]);
Reject(()=>bridge.Plan(new(0,0,0),[new(1,.001,.0005)],"VEHICULO"),"No convierte cruce bajo puente en una intersección");
var ordered=intersection.Plan(new(0,0,0),[new(9,.001,.0005),new(2,0,.0005)],"VEHICULO");
Check(ordered.Stops[0].OrderId==2&&ordered.Stops[1].Sequence==2,"Ordena y numera por distancia vial");
var campus=new StreetGraph([Line([0,0],[.001,0]) with{PedestrianOnly=true}]);
Check(campus.Plan(new(0,0,0),[new(1,0,.001)],"A_PIE").DistanceMeters>100,"Senderos del campus admiten recorridos a pie");
Reject(()=>campus.Plan(new(0,0,0),[new(1,0,.001)],"VEHICULO"),"No envía vehículos por senderos peatonales");
Reject(()=>campus.Plan(new(0,0,0),[new(1,0,.001)],"MOTO"),"No envía motos por senderos peatonales");

var corridor=new StreetGraph([Line([-.010,0],[.003,0])]);
var shortest=corridor.Plan(new(0,0,0),[new(1,0,-.001),new(2,0,.002),new(3,0,-.010)],"A_PIE");
Check(shortest.Stops.Select(s=>s.OrderId).SequenceEqual(new[]{2,1,3})&&shortest.DistanceMeters is >1550 and <1565,"Evita el rodeo del vecino más cercano y elige el mínimo total");
Check(shortest.IsOptimalOrder&&shortest.OptimizationMethod=="DIJKSTRA_HELD_KARP_OPEN_V1","La API identifica la optimización exacta");
var permuted=corridor.Plan(new(0,0,0),[new(3,0,-.010),new(1,0,-.001),new(2,0,.002)],"A_PIE");
Check(shortest.Stops.Select(s=>s.OrderId).SequenceEqual(permuted.Stops.Select(s=>s.OrderId))&&Math.Abs(shortest.DistanceMeters-permuted.DistanceMeters)<.000001,"Cambiar el orden de selección no cambia el recorrido óptimo");
var directedDeadEnd=new StreetGraph([Line([0,0],[.001,0]) with{OneWay="1"},Line([0,0],[0,.002]) with{OneWay="1"},Line([0,.002],[.001,0]) with{OneWay="1"}]);
var directedTour=directedDeadEnd.Plan(new(0,0,0),[new(1,0,.001),new(2,.002,0)],"VEHICULO");
Check(directedTour.Stops.Select(s=>s.OrderId).SequenceEqual(new[]{2,1})&&directedTour.DistanceMeters>450,"Resuelve un recorrido dirigido válido que la cercanía dejaría sin salida");
var directedFork=new StreetGraph([Line([0,0],[.001,0]) with{OneWay="1"},Line([0,0],[0,.001]) with{OneWay="1"}]);
Reject(()=>directedFork.Plan(new(0,0,0),[new(1,0,.001),new(2,.001,0)],"VEHICULO"),"Rechaza una red dirigida sin recorrido completo posible");
var open=edge.Plan(new(0,0,0),[new(1,0,.0005),new(2,0,.001)],"A_PIE");
Check(open.DistanceMeters is >110 and <112&&open.Stops[^1].OrderId==2,"El mínimo es abierto: no agrega regreso al punto de partida");
var same=edge.Plan(new(0,0,0),[new(1,0,.0005),new(2,0,.0005)],"A_PIE");
Check(same.Stops.Length==2&&same.Stops.Select(s=>s.OrderId).Distinct().Count()==2&&same.DistanceMeters<57,"Conserva medidores distintos en la misma ubicación sin sumar un rodeo");

// Independent oracle: enumerate permutations on a 100 m Manhattan grid. This does
// not use the production subset algorithm or a second call for its distances.
const double metersPerDegree=6371008.8*Math.PI/180;var step=100/metersPerDegree;
var gridLines=Enumerable.Range(0,4).SelectMany(i=>new[]{Line([i*step,0],[i*step,3*step]),Line([0,i*step],[3*step,i*step])}).ToArray();
(int x,int y)[] gridPoints=[(1,1),(3,0),(0,3),(2,2),(3,3),(2,1),(1,3),(3,1),(1,0),(0,2)];
var oraclePoints=new (int x,int y)[]{(0,0)}.Concat(gridPoints).ToArray();double oracle=double.PositiveInfinity;var used=new bool[10];
void EnumerateTours(int from,int visited,double cost){
 if(cost>=oracle)return;if(visited==10){oracle=cost;return;}
 for(int next=0;next<10;next++){if(used[next])continue;var a=oraclePoints[from];var b=oraclePoints[next+1];used[next]=true;EnumerateTours(next+1,visited+1,cost+100*(Math.Abs(a.x-b.x)+Math.Abs(a.y-b.y)));used[next]=false;}
}
EnumerateTours(0,0,0);
var ten=new StreetGraph(gridLines).Plan(new(0,0,0),gridPoints.Select((p,i)=>new RoutePoint(i+1,p.y*step,p.x*step)).ToArray(),"A_PIE");
Check(ten.IsOptimalOrder&&Math.Abs(ten.DistanceMeters-oracle)<.001,"Diez medidores: coincide con el mínimo de una enumeración independiente");
Check(ten.Stops.Length==10&&ten.Stops.Select(s=>s.OrderId).Order().SequenceEqual(Enumerable.Range(1,10))&&Math.Abs(ten.Stops.Sum(s=>s.DistanceMeters)-ten.DistanceMeters)<.001,"Visita cada medidor una vez y los tramos suman el total mostrado");
var longStreet=new StreetGraph([Line([0,0],[.02,0])]);
var twelve=longStreet.Plan(new(0,0,0),Enumerable.Range(1,12).Select(i=>new RoutePoint(i,0,i*.001)).ToArray(),"A_PIE");
var thirteen=longStreet.Plan(new(0,0,0),Enumerable.Range(1,13).Select(i=>new RoutePoint(i,0,i*.001)).ToArray(),"A_PIE");
Check(twelve.IsOptimalOrder&&!thirteen.IsOptimalOrder&&thirteen.OptimizationMethod=="DIJKSTRA_NEAREST_OPEN_V1"&&thirteen.Warnings.Any(w=>w.Contains("No garantiza")),"El límite exacto está acotado y las rutas mayores se identifican como aproximadas");
if(args.Contains("--real-network")){
 var options=new DbContextOptionsBuilder<AquaDb>().UseSqlServer("Server=np:\\\\.\\pipe\\sql\\query;Database=AquaControlDev;Integrated Security=true;Encrypt=false;TrustServerCertificate=true",o=>o.UseNetTopologySuite()).Options;
 await using var db=new AquaDb(options);
 // Read-only diagnostic against the original imported network, without modifying clients/orders.
 var road=await db.Set<Road>().AsNoTracking().Where(r=>r.Geom!=null&&r.Geom.SRID==4326).OrderBy(r=>r.Id).FirstAsync();
 var c=road.Geom!.Coordinates;var start=c[0];var target=c[c.Length/2];
 var actual=await new StreetNetwork(db).Plan(new(0,start.Y,start.X),[new(1,target.Y,target.X)],"VEHICULO");
 Check(actual.DistanceMeters>0&&actual.Path.Length>1&&actual.NetworkHash.Length==64,"Calcula sobre la capa Vías SQL Server real y genera huella de red");
 Console.WriteLine($"Red real: {actual.Path.Length} vértices, {actual.DistanceMeters:F0} m, hash {actual.NetworkHash[..12]}.");
}
Console.WriteLine($"Pruebas de alcance correctas: {count}.");
