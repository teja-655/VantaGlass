using System;

namespace VantaGlass
{
    internal static class WebArt
    {
        // Draw the terrain, sky, disk, reflected light and moving particles
        // procedurally. No network resources or host bindings are needed.
        internal static string Source(int scene)
        {
            if(scene<0 || scene>=WebScene.Names.Length)throw new ArgumentOutOfRangeException("scene");
            return @"<!doctype html><html lang='en'><head><meta charset='utf-8'>
<meta http-equiv='Content-Security-Policy' content=""default-src 'none';style-src 'unsafe-inline';script-src 'unsafe-inline'"">
<style>*{margin:0}body{background:#080b16;overflow:hidden}canvas{display:block;width:100vw;height:100vh}</style></head>
<body><canvas aria-label='Moving landscape'></canvas><script>
const p="+scene+@",
pal=[['#090612','#501328','#fa5d3a','#ffddb0','#ff793f','#290c1d','#150b17','#090811'],
     ['#020a18','#0e3c51','#4fd4bc','#e5ffef','#5fffea','#0f3342','#072034','#030b17'],
     ['#0a0720','#402879','#bb67ad','#fff1ee','#ffaaea','#301c51','#200d36','#0a0918']][p],
screenCanvas=document.querySelector('canvas'),c=screenCanvas.getContext('2d',{alpha:false}),
back=document.createElement('canvas'),b=back.getContext('2d'),pi=Math.PI,tau=pi*2;
let w,h,mid,mx,my,r,seed,stars=[],embers=[],pointer=0,cursor=0,phase=0,later=0;
const rnd=()=>((seed=Math.imul(1664525,seed)+1013904223>>>0)/4294967296);
function disk(ctx,x,y,r,tone){ctx.fillStyle=tone;ctx.beginPath();ctx.arc(x,y,r,0,tau);ctx.fill()}
function glow(ctx,x,y,r,tone){let g=ctx.createRadialGradient(x,y,0,x,y,r);g.addColorStop(0,tone);g.addColorStop(1,pal[4]+'00');ctx.fillStyle=g;ctx.fillRect(x-r,y-r,r*2,r*2)}
function height(x,k,z){
 let h0=0;for(let j=0;j<9;j++)h0+=Math.sin(x*Math.pow(2.1,j)+z*(k+j*11))*Math.pow(.51,j);
 return h0;
}
function resize(){
 let scale=Math.min(1,1920/innerWidth,1200/innerHeight);
 back.width=screenCanvas.width=w=Math.max(2,Math.floor(innerWidth*scale));
 back.height=screenCanvas.height=h=Math.max(2,Math.floor(innerHeight*scale));
 seed=21845+p;mid=.636*h;mx=w*(p===1?.52:.687);my=h*.388;r=Math.min(w*.176,h*.157);
 let sky=b.createLinearGradient(0,0,0,mid);
 sky.addColorStop(0,pal[0]);sky.addColorStop(.58,pal[1]);sky.addColorStop(1,pal[2]);
 b.fillStyle=sky;b.fillRect(0,0,w,h);
 glow(b,mx,my,r*2.7,pal[4]+'88');
 stars=Array.from({length:Math.floor(w/6)},()=>[rnd()*w,rnd()*mid*.76,.6+rnd()*.84,rnd()*tau]);
 embers=Array.from({length:84},()=>[rnd(),rnd(),.25+rnd()*.85,rnd()*tau]);
 let shade=b.createLinearGradient(0,my-r,0,my+r);
 shade.addColorStop(0,pal[3]);shade.addColorStop(1,pal[4]);
 disk(b,mx,my,r,shade);
 if(p!==0)disk(b,mx-r*.28,my-r*.34,r*.96,pal[1]);
 if(p===0)for(let y=0;y<11;y++){
  let x=(y+1)/12;let half=r*Math.sqrt(1-x*x);b.fillStyle=pal[1]+'b8';b.fillRect(mx-half,my+r*x,half*2,1+x*h*.006)}
 for(let i=0;i<3;i++){
  b.fillStyle=pal[i+5];b.beginPath();b.moveTo(0,mid);
  for(let x=0;x<w+2;x++){
   let v=x/w,away=Math.min(1,Math.abs(x-mx)/w*2.4);
   let y=mid-h*(.03+away*.29+height(v*8,i+1,i+2.1+p)*(.054+away*.029)-i*.062);
   b.lineTo(x,Math.min(mid,y));
  }b.lineTo(w,mid);b.fill();
 }
 let sea=b.createLinearGradient(0,mid,0,h);
 sea.addColorStop(0,pal[5]);sea.addColorStop(.23,pal[6]);sea.addColorStop(1,pal[7]);
 b.fillStyle=sea;b.fillRect(0,mid,w,h-mid);
}
function draw(t){
 requestAnimationFrame(draw);if(document.hidden||t-later<(window.cadence||45))return;
 phase+=Math.min(120,t-later)*.001;later=t;pointer+=(cursor-pointer)*.08;
 c.drawImage(back,0,0);
 for(let a of stars){if(Math.hypot(a[0]-mx,a[1]-my)>r*1.02){
  c.globalAlpha=.42+.33*Math.sin(phase*a[2]+a[3]);disk(c,a[0],a[1],a[2]*.72,'#fff');}}
 c.globalAlpha=1;
 if(p===1){c.save();c.globalCompositeOperation='lighter';for(let i=0;i<3;i++)for(let x=0;x<w;x+=4){
  let v=x/w,y=h*(.22+Math.sin(phase*.23+v*6+i*.49)*.065+Math.cos(phase*.16+v*11+i*.7)*.046+i*.029)+pointer*14;
  let top=y-h*(.22+.045*Math.sin(v*64+i+phase*.6));
  let g=c.createLinearGradient(0,top,0,y+8);
  g.addColorStop(0,'#39e7fe00');g.addColorStop(.87,i===2?'#90ffaa28':'#42dcfa23');g.addColorStop(1,'#42ddfb00');
  c.fillStyle=g;c.fillRect(x,top,4,y+8-top)}c.restore()}
 seed=10406;for(let i=0;i<290;i++){
  let a=rnd(),d=a*a,y=mid+d*(h-mid),reach=(.038+.14*d)*w;
  let x=mx+(rnd()-.5)*reach*2+(.007+.04*d)*w*Math.sin(i+phase*1.9+pointer*3);
  let l=(.008+.027*rnd()+d*.045)*w;
  c.globalAlpha=(1-d)*(.38+.31*Math.sin(phase*1.7+i));
  c.fillStyle=i%3?pal[4]:pal[3];c.fillRect(x-l*.5,y,l,Math.max(.65,h*.002*(1+d)))}
 c.globalAlpha=1;
 for(let a of embers){
  let x=(a[0]*w+Math.sin(phase*.36+a[3])*a[2]*w*.028+pointer*w*.02+w)%w,
  y=h*(1-((a[1]+phase*.02*a[2])%1));
  c.globalAlpha=(.45+.38*Math.cos(a[3]+phase*1.1))*Math.min(1,y/h*4,(1-y/h)*4);
  disk(c,x,y,Math.max(.6,a[2]*h*.0018),pal[3]);}
 c.globalAlpha=1;
 let v=c.createRadialGradient(w*.55,h*.47,h*.13,w*.5,h*.5,Math.max(w*.63,h*.63));
 v.addColorStop(0,'#00000000');v.addColorStop(1,'#0102148a');c.fillStyle=v;c.fillRect(0,0,w,h)
}
addEventListener('resize',resize);addEventListener('pointermove',e=>cursor=e.clientX/innerWidth-.5);
addEventListener('pointerleave',()=>cursor=0);resize();requestAnimationFrame(draw);
</script></body></html>";
        }
    }
}
