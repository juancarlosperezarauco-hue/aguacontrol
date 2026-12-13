// Produce ten fictitious meter locations from public OSM paths, never actual meter records.
const fs=require('node:fs'),crypto=require('node:crypto');
const [mapFile,boundaryFile,outputFile]=process.argv.slice(2);
if(!outputFile)throw Error('Uso: node prepare-data.cjs mapa-osm.json limite-osm.json salida.json');
const map=JSON.parse(fs.readFileSync(mapFile,'utf8').replace(/^\uFEFF/,''));
const boundary=JSON.parse(fs.readFileSync(boundaryFile,'utf8').replace(/^\uFEFF/,''));
const nodes=new Map(map.elements.filter(e=>e.type==='node').map(n=>[n.id,[n.lon,n.lat]]));
const boundaryNodes=new Map(boundary.elements.filter(e=>e.type==='node').map(n=>[n.id,[n.lon,n.lat]]));
const boundaryWay=boundary.elements.find(e=>e.type==='way'&&e.id===326801503);
if(!boundaryWay)throw Error('Se requiere el límite OSM Ciudadela Universitaria UAGRM (326801503).');
const polygon=boundaryWay.nodes.map(id=>boundaryNodes.get(id));
function inside(p,ring){let value=false;for(let i=0,j=ring.length-1;i<ring.length;j=i++){const a=ring[i],b=ring[j];if(((a[1]>p[1])!==(b[1]>p[1]))&&p[0]<(b[0]-a[0])*(p[1]-a[1])/(b[1]-a[1])+a[0])value=!value;}return value;}
const ways=map.elements.filter(e=>e.type==='way');
const allowed=new Set(['footway','path','pedestrian','steps','service','residential','living_street','unclassified','track']);
const roads=ways.filter(w=>allowed.has(w.tags?.highway)&&!['no','private'].includes(w.tags?.access)&&w.tags?.foot!=='no'&&w.nodes.every(id=>nodes.has(id)));
const parent=new Map();function root(id){if(!parent.has(id))parent.set(id,id);if(parent.get(id)!==id)parent.set(id,root(parent.get(id)));return parent.get(id);}
for(const road of roads)for(let i=1;i<road.nodes.length;i++)parent.set(root(road.nodes[i]),root(road.nodes[0]));
const sizes=new Map();for(const id of parent.keys()){const r=root(id);if(inside(nodes.get(id),polygon))sizes.set(r,(sizes.get(r)||0)+1);}
const component=[...sizes].sort((a,b)=>b[1]-a[1])[0]?.[0];
const connected=roads.filter(w=>root(w.nodes[0])===component);
const buildings=ways.filter(w=>w.tags?.building&&w.nodes.every(id=>nodes.has(id))).map(w=>({name:w.tags.name??'',ring:w.nodes.map(id=>nodes.get(id))}));
const modules=buildings.filter(b=>/^M[oó]dulo\s/i.test(b.name)).map(b=>({...b,center:b.ring.reduce((a,p)=>[a[0]+p[0]/b.ring.length,a[1]+p[1]/b.ring.length],[0,0])}));
if(modules.length<10)throw Error('No se encontraron diez módulos cartografiados.');
const distance=(a,b)=>Math.hypot((a[0]-b[0])*105900,(a[1]-b[1])*111195);
const footNodes=new Set(connected.filter(w=>['footway','path','pedestrian','service','living_street'].includes(w.tags.highway)).flatMap(w=>w.nodes));
const samples=[...footNodes].map(id=>({id,position:nodes.get(id)}));
for(const w of connected.filter(w=>['footway','path','pedestrian','service','living_street'].includes(w.tags.highway)))for(let i=1;i<w.nodes.length;i++){
 const a=nodes.get(w.nodes[i-1]),b=nodes.get(w.nodes[i]),steps=Math.ceil(distance(a,b)/15);
 for(let k=1;k<steps;k++)samples.push({id:null,sourceWayId:w.id,position:[a[0]+(b[0]-a[0])*k/steps,a[1]+(b[1]-a[1])*k/steps]});
}
const candidates=samples.filter(p=>inside(p.position,polygon)&&!buildings.some(b=>inside(p.position,b.ring))).map(p=>({...p,module:modules.toSorted((a,b)=>distance(p.position,a.center)-distance(p.position,b.center))[0]}));
const selected=[];const used=new Set();
while(selected.length<10){
 const spaced=candidates.filter(c=>selected.every(p=>distance(p.position,c.position)>=25));
 const distinct=spaced.filter(c=>!used.has(c.module.name));const options=distinct.length?distinct:spaced;
 options.sort((a,b)=>selected.length?Math.min(...selected.map(p=>distance(b.position,p.position)))-Math.min(...selected.map(p=>distance(a.position,p.position))):distance(a.position,[-63.19508,-17.77629])-distance(b.position,[-63.19508,-17.77629]));
 if(!options.length)throw Error(`No hay diez ubicaciones distintas sobre caminos conectados: ${candidates.length} candidatos, ${new Set(candidates.map(c=>c.module.name)).size} módulos, ${selected.length} seleccionados.`);
 selected.push(options[0]);used.add(options[0].module.name);
}
const data={version:'UAGRM-DEMO-20261212',description:'Medidores FICTICIOS sobre caminos OSM; referencias exteriores aproximadas, no equipos físicos ni ubicaciones verificadas en campo.',source:'https://api.openstreetmap.org/api/0.6/map.json',boundarySource:'https://www.openstreetmap.org/way/326801503',attribution:'© OpenStreetMap contributors, ODbL 1.0',roads:connected.map(w=>({id:w.id,name:w.tags.name??'Camino UAGRM',highway:w.tags.highway,oneway:w.tags.oneway??'0',bridge:w.tags.bridge??'0',tunnel:w.tags.tunnel??'0',coordinates:w.nodes.map(id=>nodes.get(id))})),points:selected.map((p,i)=>({number:i+1,label:`Punto ${String(i+1).padStart(2,'0')}`,reference:`Exterior de referencia: ${p.module.name}`,osmNodeId:p.id,longitude:p.position[0],latitude:p.position[1]}))};
fs.mkdirSync(require('node:path').dirname(outputFile),{recursive:true});fs.writeFileSync(outputFile,JSON.stringify(data,null,2)+'\n');
console.log(JSON.stringify({points:data.points,roads:data.roads.length,sha256:crypto.createHash('sha256').update(fs.readFileSync(outputFile)).digest('hex')},null,2));
