// Reproducible station mesh and texture generation, ported from the supplied original kit.
// Run: node tools/station-art/build-world-map-kit.cjs <repository root>
function buildKit(){
 const pi=Math.PI, tau=2*pi, cos=Math.cos,sin=Math.sin;
 // CPython Random integer seed / MT19937; preserves the source rock silhouettes.
 function rng(seed){
  let m=new Uint32Array(624);m[0]=19650218;
  for(let i=1;i<624;i++)m[i]=(Math.imul(1812433253,m[i-1]^(m[i-1]>>>30))+i)>>>0;
  let i=1;
  for(let k=624;k>0;k--){m[i]=((m[i]^Math.imul(m[i-1]^(m[i-1]>>>30),1664525))+seed)>>>0;if(++i>=624){m[0]=m[623];i=1}}
  for(let k=623;k>0;k--){m[i]=((m[i]^Math.imul(m[i-1]^(m[i-1]>>>30),1566083941))-i)>>>0;if(++i>=624){m[0]=m[623];i=1}}
  m[0]=0x80000000;i=624;
  function word(){if(i>=624){for(let j=0;j<624;j++){let y=(m[j]&0x80000000)|(m[(j+1)%624]&0x7fffffff);m[j]=(m[(j+397)%624]^(y>>>1)^((y&1)?0x9908b0df:0))>>>0}i=0}let y=m[i++];y^=y>>>11;y^=(y<<7)&0x9d2c5680;y^=(y<<15)&0xefc60000;y^=y>>>18;return y>>>0}
  return (a=0,b=1)=>a+(b-a)*((word()>>>5)*67108864+(word()>>>6))/9007199254740992;
 }
 const clamp=(x,a,b)=>Math.max(a,Math.min(b,x));
 class Mesh {
  constructor(){this.v=[];this.uv=[];this.f=[];this.g=[]}
  poly(v,t,g){let n=v.length, base=this.v.length;this.v.push(...v);let tx=t%4,ty=Math.floor(t/4);
   let coords=n===4?[[3,3],[61,3],[61,61],[3,61]]:n===3?[[3,3],[61,3],[32,61]]:v.map((_,i)=>[32+29*cos(i*tau/n),32+29*sin(i*tau/n)]);
   // Map rock by position instead of pasting the same little patch onto every triangle.
   if(g==="asteroid_rock"||g==="rock_outcrops"){
    let a=v[1].map((x,i)=>x-v[0][i]),b=v[2].map((x,i)=>x-v[0][i]);
    let normal=[a[1]*b[2]-a[2]*b[1],a[2]*b[0]-a[0]*b[2],a[0]*b[1]-a[1]*b[0]].map(Math.abs);
    let axis=normal.indexOf(Math.max(...normal));
    coords=v.map(([x,y,z])=>{let u=axis===0?y:x,w=axis===2?y:z*1.7;return [3+58*clamp((u+5.5)/11,0,1),3+58*clamp((w+5.5)/11,0,1)]});
   }
   this.uv.push(...coords.map(([x,y])=>[(tx+x/64)/4,1-(ty+y/64)/2]));
   for(let i=1;i<n-1;i++){this.f.push([base,base+i,base+i+1]);this.g.push(g)}
  }
  box(c,s,t,g,r=0,top=null){let [x,y,z]=c,[a,b,d]=s.map(k=>k/2),cc=cos(r),ss=sin(r);
   let v=[[-a,-b,-d],[a,-b,-d],[a,b,-d],[-a,b,-d],[-a,-b,d],[a,-b,d],[a,b,d],[-a,b,d]].map(([i,j,k])=>[x+cc*i-ss*j,y+ss*i+cc*j,z+k]);
   [[3,2,1,0],[4,5,6,7],[0,1,5,4],[1,2,6,5],[2,3,7,6],[3,0,4,7]].forEach((idx,j)=>this.poly(idx.map(i=>v[i]),j===1&&top!==null?top:t,g));
  }
  ring(ro,ri,z0,z1,n,t,g,off=0,top=null){for(let i=0;i<n;i++){let a=off+i*tau/n,b=off+(i+1)*tau/n,p=(r,q,z)=>[r*cos(q),r*sin(q),z];
   this.poly([p(ro,a,z0),p(ro,b,z0),p(ro,b,z1),p(ro,a,z1)],t,g);
   this.poly([p(ri,b,z0),p(ri,a,z0),p(ri,a,z1),p(ri,b,z1)],t,g);
   this.poly([p(ri,a,z1),p(ro,a,z1),p(ro,b,z1),p(ri,b,z1)],top??t,g);
   this.poly([p(ri,b,z0),p(ro,b,z0),p(ro,a,z0),p(ri,a,z0)],t,g);
  }}
  cone(c,r0,r1,h,n,t,g,off=0){let [x,y,z]=c,p=(r,i,zz)=>[x+r*cos(off+i*tau/n),y+r*sin(off+i*tau/n),zz],z0=z-h/2,z1=z+h/2;
   for(let i=0;i<n;i++)this.poly([p(r0,i,z0),p(r0,i+1,z0),p(r1,i+1,z1),p(r1,i,z1)],t,g);
   this.poly(Array.from({length:n},(_,i)=>p(r1,i,z1)),t,g);
   this.poly(Array.from({length:n},(_,i)=>p(r0,n-1-i,z0)),t,g);
  }
  radial(a,r,z,s,t,g,top=null){this.box([r*cos(a),r*sin(a),z],s,t,g,a,top)}
 }
 function station(kind){
  let m=new Mesh(),imp=kind==="imperial",n=imp?12:10;
  m.ring(5.65,3.65,-.60,.60,n,0,"outer_armoured_ring",0,2);
  m.ring(5.82,5.49,-.38,.38,n,1,"outer_banding",0,1);
  m.ring(3.78,3.47,-.40,.42,n,3,"inner_truss",0,1);
  m.cone([0,0,-.12],2.65,2.65,1.35,8,0,"central_hub");m.cone([0,0,-1.05],1.65,2.45,.62,8,2,"lower_core");m.cone([0,0,.86],2.48,2.08,.65,8,1,"upper_core");
  for(let i=0;i<4;i++){let a=i*pi/2;m.radial(a,3.1,0,[3.05,.78,.80],0,"radial_spokes",2);m.radial(a,4.62,.85,[1.75,1.05,.55],5,"armoured_bastions",2);
   if(imp){m.radial(a,5.6,.02,[2.65,1.8,.95],0,"docking_piers",2);for(let off of [-.64,.64])m.box([6.55*cos(a)-off*sin(a),6.55*sin(a)+off*cos(a),.47],[.8,.35,.45],1,"docking_clamps",a);m.radial(a,6.75,0,[.3,1.12,.48],4,"dock_beacons")}
   else{m.radial(a,5.5,.05,[2.4,1.2,.72],2,"broken_piers",1);m.cone([6.5*cos(a),6.5*sin(a),.65],.6,.04,2.8,5,1,"corrupted_spires",a)}
  }
  for(let i=0;i<n;i++){let a=(i+.5)*tau/n;m.radial(a,4.79,.76,[.62,1.45,.30],1,"ring_ribs",imp?5:2);m.radial(a,5.76,.10,[.22,1.15,.33],4,"ring_windows");m.radial(a,4.75,-.8,[.9,.68,.50],3,"underside_radiators");
   if(i%2===0){let x=4.52*cos(a),y=4.52*sin(a);m.box([x,y,1.19],[.70,.70,.82],2,"ring_towers",a,1);m.cone([x,y,1.86],.47,.035,imp?1:1.65,imp?4:5,1,"tower_crowns",a)}}
  m.box([0,0,1.38],[3.25,2.12,.62],5,"nave_base",1);m.box([0,0,2.02],[2.35,1.55,.83],2,"nave",5);m.cone([0,0,2.74],1.30,.28,.70,4,1,"nave_roof",pi/4);
  for(let a of [pi/4,3*pi/4,5*pi/4,7*pi/4]){let x=1.32*cos(a),y=1.32*sin(a);m.box([x,y,2.15],[.60,.60,1.82],5,"sanctum_towers",a,2);m.cone([x,y,3.25],.43,.035,imp?.70:1.7,4,1,"sanctum_spires",a);m.box([x,y,2.25],[.63,.63,.25],4,"sanctum_windows",a)}
  m.box([0,0,2.88],[.85,.85,1.6],0,"central_spire",0,1);m.cone([0,0,4.11],.61,.045,imp?1.15:1.7,4,1,"central_crown",pi/4);
  if(!imp)for(let [a,r,h] of [[.4,5.5,2.4],[2.4,5.65,1.8],[4.7,5.9,2.9]]){m.cone([r*cos(a),r*sin(a),.65+h/2],.72,.04,h,5,5,"warped_fin_growth",a);m.radial(a,4.9,-.9,[1.3,.7,.7],2,"salvage_plates")}
  return m;
 }
 function foundry(){let m=new Mesh();m.box([0,0,0],[11.8,2,.92],0,"main_keel",2);m.box([0,0,-.72],[10.4,.8,.72],3,"under_keel");
  m.box([-3.95,0,.63],[2.3,3.55,1.18],2,"command_block",1);m.box([-4.4,0,1.52],[1.3,1.5,.65],0,"bridge",2);m.box([-4.4,-.82,1.52],[1.1,.18,.30],4,"bridge_windows");
  for(let x of [-1.9,.1,2.1]){m.box([x,0,.65],[1.78,3,1.1],2,"smelter_bays",1);m.cone([x,0,1.65],.78,.78,1,8,0,"forge_reactors");m.cone([x,0,2.32],.78,.38,.38,8,1,"reactor_caps");
   for(let y of [-1.75,1.75]){m.box([x,y,-.14],[1.48,1.22,.68],3,"radiator_panels",1);m.box([x,y,.25],[1.32,.22,.18],4,"service_lights")}
   for(let y of [-.84,.84]){m.cone([x,y,1.58],.23,.23,1.36,6,6,"exhaust_stacks");m.cone([x,y,2.32],.28,.28,.13,6,1,"stack_collars")}}
  for(let y of [-2.55,2.55]){m.box([3.95,y,.03],[2.05,2.3,.62],0,"cargo_docks",2);m.box([4.75,y,.48],[.35,1.7,.35],1,"clamps");m.box([3.9,y*1.38,.01],[1.35,.22,.27],4,"dock_beacons")}
  m.box([4.45,0,.58],[2.15,2.4,1.06],0,"cargo_exchange",1);for(let x of [-5.45,5.45])m.box([x,0,-.20],[.65,1.8,1.12],2,"end_caps",1);return m;
 }
 function rock(m,seed,wide){let rand=rng(seed),n=11,angles=Array.from({length:n},(_,i)=>i*tau/n+rand(-.09,.09)),scale=angles.map(()=>rand(.82,1.16)),levels=[[.55,-2.35],[.96,-1.35],[1.05,-.28],[.82,.42],[.58,.67]],rings=[];
  for(let j=0;j<levels.length;j++){let [r,z]=levels[j];rings.push(angles.map((a,i)=>{let zz=z+(j<3?rand(-.32,.32):rand(-.09,.09)),rr=4.15*r*scale[i]*rand(.95,1.05);return [rr*cos(a)*wide,rr*sin(a),zz]}))}
  for(let j=0;j<rings.length-1;j++){let a=rings[j],b=rings[j+1];for(let i=0;i<n;i++){let q=(i+1)%n;m.poly([a[i],a[q],b[q]],7,"asteroid_rock");m.poly([a[i],b[q],b[i]],7,"asteroid_rock")}}
  for(let i=0;i<n;i++){let q=(i+1)%n;m.poly([rings[0][q],rings[0][i],[.1,-.25,-2.8]],7,"asteroid_rock");m.poly([rings[4][i],rings[4][q],[0,0,.69]],7,"asteroid_rock")}
  for(let i=0;i<n;i+=3){let a=angles[i];m.cone([3.1*wide*cos(a),3.1*sin(a),-.30],.72,.12,1.45,5,7,"rock_outcrops",a)}
 }
 function slab(m,x,y,w,h,z=.75,r=0){m.box([x,y,z],[w,h,.38],0,"anchored_foundations",r,2)}
 function mod(m,x,y,w=1.05,h=.72,height=.55,r=0,z=.90,g="hab_modules"){m.box([x,y,z+height/2],[w,h,height],0,g,r,2);m.box([x,y,z+height+.075],[w*.9,h*.88,.15],1,"roof_band",r);m.box([x+sin(r)*(h/2+.035),y-cos(r)*(h/2+.035),z+height*.58],[w*.66,.09,height*.31],4,"module_windows",r)}
 function tank(m,x,y,r=.42,h=.96,z=.84,g="storage_silos"){m.cone([x,y,z+h/2],r,r,h,10,2,g);m.cone([x,y,z+h+.11],r,r*.65,.22,10,1,"silo_caps");m.cone([x,y,z+.19],r*1.05,r*1.05,.16,10,3,"silo_braces")}
 function dome(m,x,y,r=.86,z=.86,g="pressure_domes"){let n=12,rs=[[r,0],[r,.16],[r*.88,.46],[r*.57,.71],[r*.16,.82]],p=(rr,h,i)=>[x+rr*cos(i*tau/n),y+rr*sin(i*tau/n),z+h*r];for(let k=0;k<4;k++)for(let i=0;i<n;i++){let [a,b]=rs[k],[c,d]=rs[k+1];m.poly([p(a,b,i),p(a,b,i+1),p(c,d,i+1),p(c,d,i)],k===0?1:k===1?4:i%3===0?2:0,g)}m.poly(Array.from({length:n},(_,i)=>p(rs[4][0],rs[4][1],i)),2,g)}
 function tower(m,x,y,h=1.8,chaos=false,z=.78){m.box([x,y,z+h*.34],[.53,.53,h*.68],0,"industrial_tower",0,2);m.cone([x,y,z+h*.83],.37,.055,h*.52,chaos?5:4,1,"tower_spires",pi/4);m.box([x,y,z+h*.42],[.58,.58,.17],4,"tower_beacons")}
 function walk(m,a,b,w=.25,z=.86,t=3){let [x,y]=a,[xx,yy]=b,dx=xx-x,dy=yy-y;m.box([(x+xx)/2,(y+yy)/2,z],[Math.hypot(dx,dy),w,.15],t,"service_walkways",Math.atan2(dy,dx))}
 function dock(m,a,r=3.6){let x=r*cos(a),y=r*sin(a);m.box([x,y,.28],[2.05,.85,.48],0,"berthing_spur",a,2);for(let o of [-.36,.36])m.box([x-.36*cos(a)-o*sin(a),y-.36*sin(a)+o*cos(a),.60],[.8,.18,.32],1,"dock_clamps",a);m.box([(r+.95)*cos(a),(r+.95)*sin(a),.29],[.16,.60,.26],4,"approach_beacon",a);walk(m,[1.75*cos(a),1.75*sin(a)],[(r-.65)*cos(a),(r-.65)*sin(a)],.38,.57)}
 function asteroid(name,kind,seed){let m=new Mesh(),chaos=kind==="chaos";rock(m,seed,name.includes("mine")||name.includes("forge")?1.12:1);
  if(name.includes("mine")){slab(m,-.55,.1,3.25,2);mod(m,-.9,.35,1.35,.95,.78,0,.9,"ore_processing");for(let [x,y] of [[1.25,-.95],[1.25,.1],[2.12,-.45]])tank(m,x,y,.39,.94);m.box([-2.3,-.4,1.05],[1.7,.7,.54],3,"ore_conveyor",0,1);tower(m,-2.45,.62,1.85);tower(m,-1.75,.9,1.45);dome(m,-.4,-1.18,.53);mod(m,-.45,-2,.94,.65,.48,0,.9,"airlock_lobby");walk(m,[-.5,-1.15],[-.5,-1.95],.35)}
  else if(name.includes("habitat")){slab(m,0,0,3.4,2.6);dome(m,-.96,.15,1.04);dome(m,.94,.30,.89);dome(m,.22,-1.31,.65);for(let [x,y] of [[-1.7,-1.15],[1.65,-.9],[-.15,1.48]])mod(m,x,y,.98,.70,.55);mod(m,.05,-2,1.4,.7,.66,0,.9,"airlock_lobby");walk(m,[-.96,.15],[.94,.3],.45);walk(m,[.1,-1.3],[.1,-2],.36);for(let x of [-.48,.43])tank(m,x,2,.30,.63);tower(m,2.1,1.15,1.5)}
  else if(name.includes("tankfarm")){slab(m,0,0,3.9,2.7);mod(m,0,.05,1.2,.75,.72,0,.9,"processing_lobby");for(let [x,y,r] of [[-1.3,-.9,.56],[-1.3,.55,.6],[.02,1.2,.49],[1.3,.65,.60],[1.3,-.9,.53]])tank(m,x,y,r,1.20);for(let x of [-.55,.55])tower(m,x,-1.55,1.5);for(let x of [-1.3,1.3])walk(m,[x,-.9],[x,.65],.30);dome(m,-2.15,.1,.50);mod(m,1.9,-1.7,1,.6,.5)}
  else if(name.includes("relay")){slab(m,0,0,3.1,2.25);mod(m,-.35,-.3,1.45,.9,.95,0,.9,"relay_control");dome(m,-1.55,.78,.65);mod(m,1.25,-.65,1.12,.8,.68,0,.9,"garrison_barracks");mod(m,.2,-1.48,1.2,.63,.55,0,.9,"airlock_lobby");tower(m,.8,.7,2.65);tower(m,1.7,.5,1.8);tower(m,-1.1,1.65,1.5);m.cone([.35,.9,2.9],.18,.72,.35,10,3,"dish_antenna");m.cone([.35,.9,3.19],.1,.025,.32,6,1,"dish_feed");for(let x of [-.85,.05,.95])tank(m,x,1.63,.25,.62)}
  else if(name.includes("forge")){slab(m,-.2,0,3.7,2.55);mod(m,-1.15,-.5,1.8,.95,.77,0,.9,"salvaged_forge");for(let [x,y] of [[-1.45,.75],[0,.78],[1.35,.60]]){tank(m,x,y,.46,1.16,.84,"reactor_silos");tower(m,x,y-.55,1.95,true)}dome(m,1.55,-.78,.65);mod(m,0,-1.7,1.2,.65,.54,0,.9,"airlock_lobby");for(let [a,r,h] of [[.5,2.8,2.3],[2.3,2.65,1.6],[4.2,2.9,2.7]])m.cone([r*cos(a),r*sin(a),.27+h/2],.52,.03,h,5,5,"corrupted_growth",a);walk(m,[-1.1,-.5],[1.6,-.8],.36)}
  else{slab(m,0,0,3.3,2.5);dome(m,-1,.2,.89);dome(m,1.2,.25,.67);mod(m,0,-1.4,1.45,.75,.7,0,.9,"airlock_lobby");mod(m,-1.8,-1,.9,.66,.68);m.box([.1,.7,1.35],[1.05,.88,1.2],5,"shrine_nave",0,1);tower(m,.1,.7,3.05,true);for(let [a,r,h] of [[0,2.9,2.5],[1.8,2.6,2.1],[3.2,2.75,2.8],[5,2.55,1.7]])m.cone([r*cos(a),r*sin(a),.34+h/2],.53,.025,h,5,1,"fractured_spires",a);for(let [x,y] of [[-.75,1.85],[.22,1.8]])tank(m,x,y,.34,.9)}
  dock(m,-pi/2,3.5);dock(m,chaos?.2:pi/2,3.5);return m;
 }
 const models=[["phalanx_pattern","imperial",false,1440,station("imperial")],["black_meridian_pattern","chaos",false,1320,station("chaos")],["primaris_foundry_pattern","foundry",false,756,foundry()],...[
 ["asteroid_imperial_mine","imperial",904],["asteroid_imperial_habitat","imperial",1044],["asteroid_imperial_tankfarm","foundry",1120],["asteroid_imperial_relay","imperial",1008],["asteroid_chaos_forge","chaos",988],["asteroid_chaos_shrine","chaos",922]].map(([name,k,n],i)=>[name,k,true,n,asteroid(name,k,629+i*41)])];
 const palettes={imperial:[[79,89,86],[139,117,67],[107,115,111],[43,49,50],[49,86,83],[132,133,116],[91,88,73],[32,39,42]],chaos:[[58,48,52],[119,63,48],[83,57,59],[34,27,33],[84,35,40],[111,91,77],[86,63,53],[34,26,32]],foundry:[[83,80,74],[139,75,51],[109,104,92],[44,47,45],[63,94,86],[133,120,99],[100,89,66],[32,36,39]]};
 const hash=(x,y,s)=>{let h=Math.imul(x+173,s+421)+Math.imul(y+19,374761393);h=Math.imul(h^(h>>>13),1274126177);return ((h^(h>>>16))>>>0)/4294967295};
 function atlas(kind,rocky){
  const W=512,H=256,S=128,pix=new Uint8Array(W*H),pal=[],bases=palettes[kind].map(a=>a.slice());if(rocky)bases[7]=kind==="chaos"?[76,54,55]:[77,79,81];
  const chaos=kind==="chaos",found=kind==="foundry";
  for(let i=0;i<8;i++){let base=bases[i];for(let k=0;k<16;k++)pal.push(base.map(c=>clamp(Math.round(c*(.48+k*.075)),0,255)));
   let accents=chaos?[[26,21,29],[53,30,33],[111,48,44],[184,73,48],[218,140,80],[94,78,72],[182,157,118],[65,43,48]]:[[20,27,30],[41,49,50],[87,104,102],[98,167,151],[192,214,192],[137,106,59],[209,171,85],[112,74,41]];
   if(found&&!chaos)accents[3]=[156,169,126];pal.push(...accents);for(let k=24;k<32;k++)pal.push(base.map(c=>clamp(c+k-24,0,255)));}
  function cell(t){let ox=t%4*S,oy=Math.floor(t/4)*S,idx=(x,y)=>(oy+y)*W+ox+x;return {put(x,y,c){x=Math.round(x);y=Math.round(y);if(x>=0&&x<S&&y>=0&&y<S)pix[idx(x,y)]=t*32+clamp(c,0,31)},get(x,y){return pix[idx(x,y)]-t*32},rect(x,y,w,h,c){for(let j=y;j<y+h;j++)for(let i=x;i<x+w;i++)this.put(i,j,c)},line(x,y,xx,yy,c,w=1){let n=Math.max(Math.abs(xx-x),Math.abs(yy-y),1);for(let k=0;k<=n;k++)this.rect(Math.round(x+(xx-x)*k/n),Math.round(y+(yy-y)*k/n),w,w,c)},box(x,y,w,h,c=9){this.rect(x,y,w,h,3);this.rect(x+1,y+1,w-2,h-2,c);this.line(x+1,y+1,x+w-2,y+1,13);this.line(x+1,y+1,x+1,y+h-2,12);this.line(x+1,y+h-2,x+w-2,y+h-2,4);this.line(x+w-2,y+1,x+w-2,y+h-2,4)}}}
  for(let t=0;t<8;t++){let d=cell(t),s=t*73+(chaos?250:found?500:10);for(let y=0;y<S;y++)for(let x=0;x<S;x++){let n=(hash(x>>3,y>>3,s)-.5)*2.5+(hash(x>>1,y>>1,s+1)-.5)*1.7+(hash(x,y,s+2)-.5)*.7;d.put(x,y,clamp(Math.round(8+n),5,11))}
   if(t===7&&rocky){
    const smooth=(x,y,scale)=>{let a=x/scale,b=y/scale,i=Math.floor(a),j=Math.floor(b),u=a-i,v=b-j;u=u*u*(3-2*u);v=v*v*(3-2*v);return (hash(i,j,s)*(1-u)+hash(i+1,j,s)*u)*(1-v)+(hash(i,j+1,s)*(1-u)+hash(i+1,j+1,s)*u)*v};
    for(let y=0;y<S;y++)for(let x=0;x<S;x++){let n=3.1+8*smooth(x,y,35)+3*smooth(x,y,11)+1.8*smooth(x,y,3)+.8*hash(x,y,s);d.put(x,y,clamp(Math.floor(n),2,15))}
    for(let i=0;i<19;i++){let x=Math.floor(hash(i,1,s)*126),y=Math.floor(hash(i,2,s)*126),xx=x+Math.floor(hash(i,3,s)*26)-13,yy=y+Math.floor(hash(i,4,s)*30)-15;d.line(x,y,xx,yy,4,1);d.line(x,y+1,xx,yy+1,11,1);d.line(xx,yy,xx+6,yy+11,5)}
    for(let i=0;i<12;i++){let x=8+Math.floor(hash(i,5,s)*108),y=8+Math.floor(hash(i,6,s)*108),r=2+Math.floor(hash(i,7,s)*6);for(let j=-r;j<=r;j++)for(let k=-r;k<=r;k++){let rad=Math.hypot(j,k);if(rad<r-1)d.put(x+k,y+j,5);else if(rad<=r)d.put(x+k,y+j,j<0?4:12)}}
    if(chaos)for(let i=0;i<5;i++){let x=12+i*23,y=15+Math.floor(hash(i,11,s)*65);d.line(x,y,x+10,y+17,17,2);d.line(x+10,y+17,x+4,y+38,18,1);d.line(x+4,y+38,x+15,y+47,17)}
    continue;
   }
   if(t===0||t===2||t===7){for(let row=0;row<4;row++){let y=row*32,offset=row%2?16:0;for(let x=-offset;x<S;x+=32){d.box(x+1,y+1,31,31,8+(row+x/32>1?1:0));d.rect(x+5,y+6,21,2,11);d.rect(x+5,y+25,21,2,6);for(let [xx,yy] of [[4,4],[26,4],[4,26],[26,26]]){d.rect(x+xx,y+yy,2,2,3);d.put(x+xx,y+yy,14)}if(t===2&&((row+Math.floor(x/32))&1)===0){d.box(x+8,y+9,16,13,6);for(let j=0;j<3;j++)d.rect(x+10,y+11+j*3,12,1,3)}if(t===7)d.rect(x+7,y+10,18,10,3)}}}
   if(t===1){for(let x=0;x<S;x+=32){d.box(x+1,1,30,126,9);d.rect(x+4,6,4,116,5);d.rect(x+9,6,2,116,14);d.rect(x+22,6,4,116,6);for(let y=12;y<122;y+=21){d.rect(x+13,y,6,4,3);d.rect(x+13,y,6,1,14)}}}
   if(t===3){d.box(0,0,S,S,5);for(let y=6;y<S-4;y+=7){d.rect(5,y,118,4,16);d.rect(5,y,118,1,12)}for(let x=12;x<S;x+=26){d.rect(x,3,5,122,6);d.rect(x,3,1,122,13)}}
   if(t===4){d.rect(0,0,S,S,16);for(let y=6;y<S;y+=42)for(let x=5;x<S;x+=24){d.box(x,y,20,34,17);d.rect(x+3,y+4,14,25,18);d.rect(x+3,y+4,3,25,19);d.rect(x+3,y+4,14,3,19);d.rect(x+3,y+25,14,3,17);d.rect(x+9,y+6,2,22,16);if((x+y)%5===0)d.rect(x+4,y+5,4,4,20)}}
   if(t===5){d.box(1,1,126,126,8);for(let x=5;x<S;x+=31){d.rect(x,5,6,117,4);d.rect(x+1,5,2,117,13);let cx=x+18;for(let y=18;y<107;y++){let half=y<33?Math.floor((y-15)*.65):9;d.rect(cx-half,y,2*half+1,1,16);if(y>23&&y<100)d.rect(cx-half+2,y,Math.max(1,2*half-3),1,chaos?18:19);d.put(cx-1,y,17)}d.rect(cx-10,101,21,4,5);d.rect(cx-11,105,23,2,13)}}
   if(t===6){d.box(0,0,S,S,5);for(let x=7;x<S;x+=24){d.rect(x,4,13,120,3);d.rect(x+1,4,10,120,8);d.rect(x+3,4,3,120,13);for(let y=11;y<S;y+=34){d.box(x-3,y,19,8,9);d.rect(x-1,y+2,15,2,12)}}}
   if(chaos&&[0,1,2,5].includes(t)){for(let i=0;i<7;i++){let x=Math.floor(hash(i,10,s)*115)+5,y=Math.floor(hash(i,11,s)*115)+5,xx=x+Math.floor(hash(i,12,s)*20)-10,yy=y+Math.floor(hash(i,13,s)*25)-12;d.line(x,y,xx,yy,16,2);d.line(xx,yy,xx+5,yy+7,18,1)}}
   if(found&&t===2){for(let x=4;x<124;x++)for(let y=54;y<64;y++)d.put(x,y,((x+y)>>3)&1?16:22)}
   if(!chaos&&t===0){d.rect(5,54,118,3,5);d.rect(5,55,118,1,12)}
  }
  return {W,H,pix,pal};
 }
 const crcTable=Array.from({length:256},(_,i)=>{let n=i;for(let k=0;k<8;k++)n=(n&1)?(0xedb88320^(n>>>1)):(n>>>1);return n>>>0});
 const concat=(...parts)=>{let a=new Uint8Array(parts.reduce((s,p)=>s+p.length,0)),i=0;for(let p of parts){a.set(p,i);i+=p.length}return a};
 const be=n=>Uint8Array.of(n>>>24,n>>>16&255,n>>>8&255,n&255);
 function chunk(s,data){let name=Uint8Array.from([...s].map(c=>c.charCodeAt(0))),a=concat(name,data),crc=0xffffffff;for(let x of a)crc=crcTable[(crc^x)&255]^(crc>>>8);return concat(be(data.length),a,be((crc^0xffffffff)>>>0))}
 function png(w,h,pix,pal){let rgb=pal?1:3,raw=new Uint8Array(h*(w*rgb+1));for(let y=0;y<h;y++)raw.set(pix.subarray(y*w*rgb,(y+1)*w*rgb),y*(w*rgb+1)+1);let a=1,b=0;for(let x of raw){a=(a+x)%65521;b=(b+a)%65521}
  let blocks=[Uint8Array.of(0x78,0x01)];for(let p=0;p<raw.length;p+=65535){let n=Math.min(65535,raw.length-p),last=p+n===raw.length;blocks.push(Uint8Array.of(last?1:0,n&255,n>>>8,(~n)&255,((~n)>>>8)&255),raw.subarray(p,p+n))}blocks.push(be((b<<16)|a));
  return concat(Uint8Array.of(137,80,78,71,13,10,26,10),chunk("IHDR",concat(be(w),be(h),Uint8Array.of(8,pal?3:2,0,0,0))),...(pal?[chunk("PLTE",Uint8Array.from(pal.flat()))]:[]),chunk("IDAT",concat(...blocks)),chunk("IEND",new Uint8Array(0)));
 }
 function meshBytes(m){let a=new Uint8Array(12+20*m.v.length+12*m.f.length),dv=new DataView(a.buffer);a.set([73,67,77,49]);dv.setInt32(4,m.v.length,true);dv.setInt32(8,m.f.length,true);let o=12;
  for(let i=0;i<m.v.length;i++){let [x,y,z]=m.v[i].map(n=>Number(n.toFixed(5))),[u,v]=m.uv[i];for(let n of [x,z,y,u,v]){dv.setFloat32(o,n,true);o+=4}}
  for(let [a,b,c] of m.f)for(let n of [a,c,b]){dv.setInt32(o,n,true);o+=4}if(o!==dv.byteLength)throw Error("length");return a;
 }
 const dot=(a,b)=>a.reduce((s,x,i)=>s+x*b[i],0);
 const sub=(a,b)=>a.map((x,i)=>x-b[i]);
 const cross=(a,b)=>[a[1]*b[2]-a[2]*b[1],a[2]*b[0]-a[0]*b[2],a[0]*b[1]-a[1]*b[0]];
 function render(m,a,size=256,az=42,el=29){az*=pi/180;el*=pi/180;let cam=[cos(el)*cos(az),cos(el)*sin(az),sin(el)],right=[-sin(az),cos(az),0],up=cross(cam,right),p=m.v.map(v=>[dot(v,right),dot(v,up),dot(v,cam)]),lo=[0,1].map(i=>Math.min(...p.map(v=>v[i]))),hi=[0,1].map(i=>Math.max(...p.map(v=>v[i]))),sc=size*.88/Math.max(hi[0]-lo[0],hi[1]-lo[1]);p=p.map(([x,y,z])=>[(x-(lo[0]+hi[0])/2)*sc+size/2,-(y-(lo[1]+hi[1])/2)*sc+size/2,z]);
  let buf=new Uint8Array(size*size*3),depth=new Float32Array(size*size);depth.fill(-Infinity);
  for(let i=0;i<size*size;i++){buf.set([15,21,28],i*3)}
  let light=[-.1,.55,.83],ln=Math.hypot(...light);light=light.map(x=>x/ln);
  for(let f of m.f){let [aa,bb,cc]=f.map(i=>p[i]),[u,v,w]=f.map(i=>m.uv[i]),norm=cross(sub(m.v[f[1]],m.v[f[0]]),sub(m.v[f[2]],m.v[f[0]])),l=Math.hypot(...norm);if(l<1e-8)continue;let sh=.44+.56*Math.max(0,dot(norm,light)/l),den=(bb[1]-cc[1])*(aa[0]-cc[0])+(cc[0]-bb[0])*(aa[1]-cc[1]);if(Math.abs(den)<1e-7)continue;
   for(let y=Math.max(0,Math.floor(Math.min(aa[1],bb[1],cc[1])));y<=Math.min(size-1,Math.ceil(Math.max(aa[1],bb[1],cc[1])));y++)for(let x=Math.max(0,Math.floor(Math.min(aa[0],bb[0],cc[0])));x<=Math.min(size-1,Math.ceil(Math.max(aa[0],bb[0],cc[0])));x++){let i=y*size+x,b0=((bb[1]-cc[1])*(x-cc[0])+(cc[0]-bb[0])*(y-cc[1]))/den,b1=((cc[1]-aa[1])*(x-cc[0])+(aa[0]-cc[0])*(y-cc[1]))/den,b2=1-b0-b1;if(Math.min(b0,b1,b2)<-1e-5)continue;let z=b0*aa[2]+b1*bb[2]+b2*cc[2];if(z<=depth[i])continue;depth[i]=z;let tx=clamp(Math.floor((b0*u[0]+b1*v[0]+b2*w[0])*a.W),0,a.W-1),ty=clamp(Math.floor((1-b0*u[1]-b1*v[1]-b2*w[1])*a.H),0,a.H-1),c=a.pal[a.pix[ty*a.W+tx]];buf[i*3]=Math.round(c[0]*sh);buf[i*3+1]=Math.round(c[1]*sh);buf[i*3+2]=Math.round(c[2]*sh)}
  }return buf;
 }
 // Fingerprints of the original uploaded OBJ coordinates (five decimals) and triangle index order.
 const originalGeometry={"asteroid_chaos_forge":["e5fbe9b8","fc4ea128"],"asteroid_chaos_shrine":["58458776","bb1164b3"],"asteroid_imperial_habitat":["fc800178","d669bb69"],"asteroid_imperial_mine":["a7a92796","bf80867c"],"asteroid_imperial_relay":["087b2ede","01fb2890"],"asteroid_imperial_tankfarm":["3f49a2d3","13ab9f21"],"black_meridian_pattern":["be77437c","3f363e83"],"phalanx_pattern":["9e726ac9","65371525"],"primaris_foundry_pattern":["3859daa1","fe356655"]};
 function fingerprint(values){let h=2166136261;for(let n of values)for(let k=0;k<4;k++){h=Math.imul(h^((n>>>(8*k))&255),16777619)>>>0}return h.toString(16).padStart(8,"0")}
 let files={},report=[],sheet=new Uint8Array(768*768*3),atlases={};
 for(let i=0;i<models.length;i++){let [name,kind,rocky,n,m]=models[i];if(m.f.length!==n||m.v.length>65535||m.v.some(v=>v.some(x=>!Number.isFinite(x))))throw Error(name+" triangle/vertex validation "+m.f.length+" vs "+n);
  let a=atlases[kind+rocky]??(atlases[kind+rocky]=atlas(kind,rocky)),prefix="src/Art/StationModels/iom_station_"+name;
  files[prefix+".meshbytes"]=meshBytes(m);files[prefix+"_model.png"]=png(a.W,a.H,a.pix,a.pal);
  let image=render(m,a,256);for(let y=0;y<256;y++)sheet.set(image.subarray(y*768,(y+1)*768),((Math.floor(i/3)*256+y)*768+(i%3)*256)*3);
  let coordinateHash=fingerprint(m.v.flat().map(x=>Math.round(Number(x.toFixed(5))*100000))),topologyHash=fingerprint(m.f.flat());
  report.push({name,coordinateHash,topologyHash,originalCoordinateHash:originalGeometry[name][0],originalTopologyHash:originalGeometry[name][1],geometryMatchesOriginal:coordinateHash===originalGeometry[name][0]&&topologyHash===originalGeometry[name][1],triangles:n,vertices:m.v.length,atlas:[a.W,a.H],firstVertex:m.v[0].map(x=>Number(x.toFixed(5))),meshBytes:files[prefix+".meshbytes"].length,textureBytes:files[prefix+"_model.png"].length});
 }
 files["media/StationArt/world-map-texture-review.png"]=png(768,768,sheet,null);
 return {files,report};
}
if(require.main===module){const fs=require('fs'),path=require('path'),root=process.argv[2]||'.';const kit=buildKit();for(const [p,b] of Object.entries(kit.files)){const file=path.join(root,p);fs.mkdirSync(path.dirname(file),{recursive:true});fs.writeFileSync(file,b)}console.log(JSON.stringify(kit.report,null,2));}
module.exports=buildKit;
