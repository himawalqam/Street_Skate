// Original print plates. Offline only: Node + @napi-rs/canvas 1.2.1.
// node Tools/rooftop-print.cjs [output directory] (defaults to Assets/StreetSkate).
const {createCanvas, Path2D} = require('@napi-rs/canvas');
const fs = require('node:fs'), path = require('node:path');
const out = process.argv[2] || path.join(__dirname, '../Assets/StreetSkate');
const ink='#091f35', blue='#234460', cream='#fff1cf', gold='#ffbe3d', red='#ff5426', mint='#5ff7c4';
let page,c,seed;
function start(w,h){
    page=createCanvas(w,h);
    c=page.getContext('2d');
    c.lineJoin='round';
    seed=729;
}
function save(name){
    const file=path.join(out,name+'.png');
    fs.mkdirSync(path.dirname(file),{recursive:true});
    fs.writeFileSync(file,page.toBuffer('image/png'));
}
function rand(){seed=seed*16807%2147483647;return seed/2147483647}
function box(x,y,w,h,col){c.fillStyle=col;c.fillRect(x,y,w,h)}
function dot(x,y,r,col){c.beginPath();c.arc(x,y,r,0,Math.PI*2);c.fillStyle=col;c.fill()}
function pathArt(d,col,edge,width=2){
    const p=new Path2D(d);
    if(col){c.fillStyle=col;c.fill(p)}
    if(edge){c.lineWidth=width;c.strokeStyle=edge;c.stroke(p)}
}
function line(x,y,u,v,w,col){pathArt('M'+x+' '+y+'L'+u+' '+v,null,col,w)}
function at(x,y,s,angle,draw){
    c.save();c.translate(x,y);c.scale(s,s);c.rotate(angle);draw();c.restore();
}
function cloud(x,y,s,lit,shade){
    at(x,y,s,0,()=>{
        pathArt('M-103 0L-59 -5Q-53 -18 -36 -16Q-31 -31 -14 -29Q7 -66 39 -35Q58 -38 66 -22Q91 -24 105 -9L176 -3L66 0Z',lit);
        pathArt('M-33 -5L-14 -10Q-4 -27 14 -22Q20 -35 41 -23L52 -15Q72 -16 82 -9L117 -5Z',shade);
        pathArt('M-81 6L39 4L8 7L-70 8ZM79 3L150 5L103 7Z',lit);
    });
}
function tower(x,y,s,col,lit){
    at(x,y,s,0,()=>{
        for(const side of [-1,1]){
            line(13*side,-36,17*side,0,4,col);
            line(13*side,-31,-16*side,-3,2,col);
        }
        box(-20,-66,40,34,col);box(-18,-65,10,31,lit);
        pathArt('M-24 -65L0 -78L24 -65Z',col);
        for(const h of [-60,-43,-34])box(-21,h,42,2,col);
        box(-24,-31,48,4,col);
    });
}
function crane(x,y,s,col){
    at(x,y,s,0,()=>{
        for(const i of [-5,5])box(i,-91,3,91,col);
        for(let h=-88;h<0;h+=11)line(-4,h,6,h+10,2,col);
        box(-38,-84,147,4,col);box(-36,-80,21,10,col);box(-8,-93,24,13,col);
        pathArt('M-33 -84L0 -111L95 -84M-5 -85L0 -111L7 -85',null,col,2);
        line(81,-83,81,-56,1.4,col);box(78,-58,6,7,col);
    });
}
function bird(x,y,s,col){
    at(x,y,s,0,()=>pathArt('M-13 -5Q-5 -5 0 0Q6 -8 15 -7Q4 -3 0 4Z',col));
}
function city(y,col,lit,span,size){
    for(let x=-2;x<span;){
        const w=Math.round((19+rand()*42)*size), top=Math.round(y-(rand()*72)*size);
        box(x,top,w+1,400,col);
        box(x+2,top,w*.22,400,lit);
        box(x+w*.3,top-6,w*.42,6,col);
        if(rand()<.36)box(x+w*.68,top-18,2,19,col);
        x+=w;
    }
}
function rider(x,y,s,pose,tilt=0){
    const low=pose==='low', reach=pose==='line', fly=pose==='air';
    const skin='#fba45f',shade='#b84a2a';
    at(x,y,s,tilt,()=>{
        // Board, trucks and rubber.
        for(const u of [-29,29]){
            box(u-4,-11,8,6,ink);dot(u,-5,5.5,ink);dot(u,-5,3,gold);dot(u,-5,1,ink);
        }
        pathArt('M-50 -18L-37 -15H36L51 -20L46 -12L35 -9H-34L-46 -12Z',gold,ink,2.6);
        const hip=low?[-22,-42]:fly?[-12,-64]:[-9,-69];
        function leg(knee,foot,cloth){
            const [a,b]=hip,[u,v]=knee;
            const d='M'+a+' '+b+'L'+u+' '+v+'L'+foot+' -23';
            pathArt(d,null,ink,20);pathArt(d,null,cloth,14);
            line(u-4,v+2,foot-4,-26,2,'#47667c');
            at(foot,-16,1,0,()=>{
                pathArt('M-7 -11L5 -10L9 -6L18 -4L19 0H-9Z',ink,ink);
                box(-8,-3,26,3,cream);line(1,-6,8,-8,2,cream);
            });
        }
        leg(low?[3,-39]:fly?[1,-42]:[-6,-48],-29,'#173148');
        leg(low?[28,-47]:fly?[31,-55]:[22,-48],19,blue);
        const angle=low?1.04:reach?-.07:fly?.6:.35;
        at(...hip,1,angle,()=>{
            const arm=(d,fist)=>{
                pathArt(d,null,ink,13);pathArt(d,null,skin,8);
                at(...fist,1,fist[0]<0?Math.PI:0,()=>{
                    pathArt('M-3 -4L2 -7L6 -6L6 -4L11 -3L9 1L5 4L-3 4Z',skin,ink,2);
                });
            };
            if(reach)arm('M7 -37L20 -54L37 -78',[37,-78]);
            else if(low)arm('M7 -35L21 -51L27 -29',[27,-29]);
            else arm('M7 -33L29 -27L49 -44',[49,-44]);
            pathArt('M-24 -1L-18 -16L-24 -34L-6 -48L11 -45L21 -29L12 -23L16 1L5 -4L-7 2Z',red,ink,3);
            pathArt('M-22 -3L-11 -22L-8 -10L5 -16L-1 -6L13 -7L0 0Z','#bd3024');
            pathArt('M5 -43L10 -31L12 -8L6 -17L1 -33Z',cream);
            pathArt('M-6 -48L-5 -62L13 -65L18 -57L22 -54L17 -52L15 -43L8 -44L3 -40Z',skin,ink,2.5);
            pathArt('M-6 -47L-3 -59L6 -52L3 -44Z',shade);
            pathArt('M-14 -53L-21 -60L-13 -59Q-12 -76 3 -74Q15 -75 18 -64L9 -59L5 -52L1 -55L-4 -47Z',ink);
            pathArt('M-24 -61L-11 -67L13 -67L15 -63L-10 -61Z',blue);
            line(-11,-68,1,-70,2,cream);line(11,-58,16,-59,2,ink);
            if(low)arm('M-14 -33L-26 -17L-30 5',[-30,5]);
            else arm('M-12 -33L-34 -21L-57 -20',[-57,-20]);
            pathArt('M-3 -43Q-15 -51 -34 -33L-24 -19L-6 -27Z',red,ink,2.5);
            line(-29,-33,-17,-41,3,'#ffae56');
        });
    });
}
function arrow(x,y,u,v,bend=0,col=cream){
    const mx=(x+u)/2,my=(y+v)/2+bend;
    for(const [color,w] of [[ink,9],[col,5]]){
        pathArt('M'+x+' '+y+'Q'+mx+' '+my+' '+u+' '+v,null,color,w);
    }
    at(u,v,1,Math.atan2(v-my,u-mx),()=>pathArt('M8 0L-12 -10L-9 0L-12 10Z',col,ink,2.5));
}
function deck(x,y,w){
    box(x,y,w,150,ink);box(x+4,y+4,w-8,8,cream);box(x+4,y+12,w-8,6,'#d97544');
    box(x+6,y+25,w-12,130,blue);
    for(let i=x+16;i<x+w-27;i+=48){
        box(i,y+27,25,78,ink);box(i+3,y+33,15,24,'#427082');
        box(i+3,y+33,15,5,'#72adb0');dot(i,y+15,2,ink);
    }
}
function lamp(x,y,on){
    const color=on?mint:'#ff543c';
    dot(x,y,24,ink);dot(x,y,20,'#4e6471');dot(x,y,16,ink);dot(x,y,12,color);dot(x-3,y-3,4,cream);
    if(on)for(let i=-2;i<=2;i++)at(x,y,1,i*.64,()=>line(0,-29,0,-37,4,mint));
}
function stripes(x,y,w){
    box(x,y,w,13,ink);
    for(let u=x+3;u<x+w-19;u+=22)at(u,y,1,0,()=>pathArt('M0 12L8 1H19L11 12Z',gold));
}
function panel(i,draw){
    c.save();c.translate(i*342,0);
    c.clip(new Path2D('M'+(i?23:0)+' 0H365L'+(i===2?365:319)+' 320H-23Z'));
    draw();c.restore();
}
function guide(name,sky,frames){
    start(1024,320);
    box(0,0,1024,320,sky);
    dot(805,83,56,'#ffe4a2');
    for(const x of [20,460,930])cloud(x,73+x%45,.83,'#ffeeca','#ffcd9e');
    for(let j=0;j<8;j++)for(let i=0;i<172;i++)dot(i*6+j%2*3,j*6,1.8-j*.2,'#1837594a');
    city(183,'#acd5cb','#cce5cf',1024,1);
    crane(603,216,1.3,'#6299a0');tower(43,222,1.1,'#6299a0','#81b8b7');
    city(242,'#639ea2','#83b7b2',1024,1.1);
    city(312,'#34677a','#488294',1024,1.2);
    for(const x of [70,735,965])bird(x,43+x%17,.7,blue);
    frames.forEach((f,i)=>panel(i,f));
    for(const x of [342,684])line(x+23,0,x-23,320,8,ink);
    save('Resources/Tutorial/'+name);
}
function hook(x,y,green){
    box(x-5,0,10,y,ink);box(x-1,0,3,y,gold);
    box(x-31,y-7,62,14,ink);lamp(x,y,green);
}
guide('02-hook','#53bbc1',[
    ()=>{deck(-30,264,179);rider(133,230,1.22,'air',-.27);arrow(194,185,302,93,-60);},
    ()=>{hook(216,49,false);line(216,54,144,141,6,ink);line(216,54,144,141,3,cream);
        rider(106,293,1.06,'line',.05);arrow(174,267,291,191,62);},
    ()=>{hook(69,51,true);deck(222,246,161);rider(162,168,1.04,'air',.15);arrow(222,121,292,218,-46,mint);}
]);
function duct(x,w){
    box(x,0,w,130,ink);box(x+6,0,w-12,108,blue);
    for(let i=x+8;i<x+w-8;i+=28)box(i,0,5,77,'#426373');
    box(x-3,60,w+6,37,ink);box(x+1,64,w-2,28,'#637d85');
    for(let i=x+11;i<x+w-15;i+=32){box(i,70,19,5,ink);box(i,81,19,5,ink)}
    stripes(x+2,111,w-4);box(x+8,129,29,5,mint);box(x+w-37,129,29,5,mint);
}
guide('03-duct','#efa066',[
    ()=>{deck(-40,266,450);duct(240,185);rider(109,266,1.34,'low');arrow(173,54,173,145);},
    ()=>{deck(-40,266,450);duct(-10,375);rider(132,266,1.26,'low');arrow(226,217,306,217);},
    ()=>{deck(-40,266,450);duct(-63,151);rider(183,266,1.32,'ride');arrow(269,163,302,69,-32,mint);}
]);
function bridge(open){
    deck(-30,262,274);box(35,259,133,9,'#ff8b1e');
    box(181,199,56,63,ink);box(186,206,46,47,'#65747a');stripes(186,238,46);
    lamp(209,207,open);
    rider(102,259,1.13,'ride');
    if(open){deck(270,262,92);box(270,262,92,7,mint);arrow(250,161,307,161,0,mint);}
    else for(let j=0;j<3;j++)line(21,237-j*14,58-j*7,237-j*14,4,cream);
}
guide('06-brake-bridge','#ef9468',[
    ()=>bridge(false),()=>bridge(true),
    ()=>{deck(-40,264,106);deck(110,243,116);box(110,243,116,7,mint);deck(275,235,103);
        rider(98,175,.96,'air',-.14);arrow(59,234,159,219,-88);arrow(185,216,305,206,-152,mint);}
]);
function beam(x,y,w){
    box(x,y,w,35,ink);box(x+4,y+4,w-8,23,'#46667a');
    box(x+4,y+4,w-8,4,cream);box(x+6,y+11,w-12,3,ink);
    for(let i=x+14;i<x+w-10;i+=38)dot(i,y+20,2,ink);
}
function rail(x,y,w){
    for(let u=x+17;u<x+w;u+=75)box(u,y,7,145,ink);
    box(x,y,w,14,ink);box(x+1,y,w-2,7,gold);
}
guide('11-relay','#6faccb',[
    ()=>{deck(-40,268,420);rider(97,268,1.24,'ride');box(190,125,99,143,ink);box(196,131,87,123,'#e5772d');
        stripes(196,238,87);lamp(225,158,true);lamp(225,207,true);
        pathArt('M265 151L248 191H261L251 222L278 179H265L277 151Z',cream);},
    ()=>{rail(-30,242,172);beam(147,242,245);rider(122,242,1.21,'air',-.15);arrow(191,182,294,182);},
    ()=>{beam(-40,243,175);rail(173,243,201);rider(92,212,1.03,'air',-.18);arrow(148,158,267,216,-94,mint);}
]);
// Keep the sun off the center and leave room for the HUD.
function sky(){
    start(960,540);
    const grad=c.createLinearGradient(0,0,0,312);
    grad.addColorStop(0,'#73bed7');grad.addColorStop(.55,'#c5e9e5');grad.addColorStop(1,'#fff1cb');
    box(0,0,960,540,grad);
    const light='#fff9dc',coral='#ffdfb3';
    dot(677,140,59,'#fff1bd');dot(677,140,54,'#fffbdc');
    for(let i=0;i<7;i++)box(607+i*3,155+i*6,140-i*5,1+i*.47,'#ffe1ba');
    cloud(58,150,1.42,light,coral);cloud(172,157,.63,light,coral);
    cloud(382,189,.63,light,coral);cloud(779,174,1.14,light,coral);
    cloud(911,151,1.76,light,coral);cloud(888,184,.7,light,coral);
    pathArt('M0 99L243 74L0 107ZM960 82L738 112L960 87ZM532 161L642 154L577 160Z','#fffae6ac');
    // Seabirds and the far suspension bridge.
    for(const [x,y,s] of [[512,108,.8],[542,96,.48],[552,120,.56],[294,144,.44],[311,137,.3]])
        bird(x,y,s,'#648c9d');
    city(254,'#bdd8d4','#d3e4d7',960,.74);
    const steel='#b3cfd0';
    for(const x of [135,404]){
        box(x,159,9,100,steel);box(x+2,153,5,10,steel);
        for(let i=1;i<=(x===404?13:16);i++){
            let t=i/17,drop=x===404?136*t-84*t*t:4*t*(1-t)*44;box(x+i*15.8,166+drop,1.6,57-drop,steel);
        }
    }
    pathArt('M-130 166Q5 254 139 166Q274 254 408 166Q543 234 630 218',null,steel,2.5);
    box(0,222,625,5,steel);
    city(283,'#96bac3','#b5cdd0',960,.81);
    save('Art/Urban Comic/Terrace Static Background');
}
function district(name,top,mid,horizon,sunX,sunY,lit,shade,far,near){
    start(960,540);
    const grad=c.createLinearGradient(0,0,0,290);
    grad.addColorStop(0,top);grad.addColorStop(.61,mid);grad.addColorStop(1,horizon);
    box(0,0,960,540,grad);
    const evening=name==='Sundown',port=name==='Harbor';
    const r=evening?73:44;
    dot(sunX,sunY,r,'#fff6c7');
    for(let i=0;i<6;i++)box(sunX-r,sunY+15+i*6,r*2,1+i*.45,mid);
    for(const [x,y,s] of [[8,159,1.14],[187,145,.77],[418,186,.42],[710,139,.86],[936,154,1.5]])
        cloud(x,y+(evening?19:port?-11:0),s,lit,shade);
    for(let i=0;i<5;i++)bird((port?395:246)+i*24,124-26*Math.sin(i*.68),i===2?.88:.48,near);
    if(evening){
        pathArt('M0 185L135 150L300 204L444 163L493 173L568 155L760 230L960 181V300H0Z',far);
        city(253,far,shade,960,1.02);
        for(const x of [121,160,397,430,829]){
            c.save();c.translate(0,x%47);
            box(x,134,22,108,near);box(x+18,134,4,108,shade);
            box(x+6,127,10,8,near);box(x+10,98,2,32,near);c.restore();
        }
    }else if(port){
        pathArt('M0 189L141 172L270 194L423 168L513 192L660 162L731 178L832 151L960 164V260H0Z',far);
        for(let x of [40,176,613,812]){
            crane(x,239,x===613?1.19:.86,near);
        }
        box(0,224,960,100,shade);
        for(let i=0;i<42;i++)box(rand()*960,224+rand()*40,rand()*95,1.4,lit);
    }else{
        for(const x of [46,216,419,865]){
            for(const off of [0,24]){
                box(x+off,128+off,15,130,far);box(x+off+10,128+off,5,130,shade);
                for(let j=0;j<3;j++)box(x+off,132+off+j*14,15,6,lit);
            }
            pathArt('M'+x+' 127q-41 -25 -133 -19q79 -19 135 9Z',lit);
        }
        city(250,far,shade,960,.7);
        for(let x=0;x<960;x+=51)if(x<210||x>650||x>335&&x<510){
            at(x,202,1,0,()=>pathArt('M0 3L51 -19V75H0Z',near));
            for(let i=0;i<4;i++)box(x+6+10*i,207,7,11,shade);
        }
    }
    city(292,near,far,960,.94);
    save('Art/Urban Comic/'+name+' Static Background');
}
district('Foundry','#738ea7','#ffd4a3','#ffe4af',583,135,'#fff1cb','#f3ba8e','#c89d8c','#957f85');
district('Harbor','#2da5c0','#8cdbdb','#d8eee1',234,120,'#fff8de','#d6efdc','#92cac8','#64a1ae');
district('Sundown','#77569a','#fa826e','#ffd183',645,173,'#ffe39e','#ffaf71','#cf737b','#a4607b');
function skyline(){
    start(1024,256);
    const dark='#bfbfca', face='#e4e2df', light='#ffefe1';
    // Silhouettes and alternating fire escapes. First/last roofs meet at the wrap.
    tower(69,86,.79,dark,light);
    crane(520,101,.79,dark);
    crane(646,106,.68,face);
    tower(879,85,.85,dark,light);
    for(const x of [340,359,779]){
        box(x,18,12,86,dark);box(x+1,18,5,86,face);
        for(let y=22;y<61;y+=16)box(x,y,12,6,light);
    }
    let x=0;
    const heights=[88,83,114,99,91,63,83,97,115,86,99,69,107,95,77,111,102,79,91,88];
    heights.forEach((y,i)=>{
        const w=[44,53,35,68,52,59,32,53,61,42,55,50,34,58,57,39,43,60,71,58][i];
        if(i%3===0){box(x+10,y-8,22,8,face);box(x+23,y-8,9,8,dark)}
        if(i%4===2){
            box(x+6,y-31,2,31,dark);
            for(let k=0;k<3;k++)box(x+1,y-27+k*5,14,1,dark);
        }
        box(x,y,w,256,face);box(x+w*.7,y,w*.31,256,dark);
        box(x,y,w,2,light);box(x,y+2,w,3,dark);
        for(let j=0;j<6;j++){
            if(i%3===1){box(x+3,y+9+j*13,w*.61,5,'#adb1c0');box(x+4,y+10+j*13,w*.22,2,light)}
            else for(let a=5;a<w*.7-5;a+=10){
                box(x+a,y+10+j*13,5,7,rand()<.23?light:'#bec3cf');
            }
        }
        x+=w;
    });
    box(x,88,1024-x,200,face);box(x,88,1024-x,2,light);box(x,90,1024-x,3,dark);
    for(let i=0;i<2;i++){
        pathArt('M69 '+(72+i*5)+' Q140 '+(125+i*6)+' 240 82 Q338 127 440 78',null,face,1);
    }
    for(const p of [240,440]){box(p,56,3,63,dark);box(p-8,62,19,2,dark)}
    for(let i=0;i<1024;i+=64){
        const h=142+Math.floor(rand()*42);
        box(i,h,64,126,'#9293a5');box(i,h,64,3,'#b8b8ba');
        for(let j=0;j<4;j++)box(i+6+j*14,h+12,7,20,'#b6b5c3');
    }
    save('Art/Urban Comic/Terrace Scrolling Skyline');
}
function coping(){
    start(2172,168);
    box(0,0,2172,168,ink);
    box(0,0,2172,14,'#fff0bb');box(0,14,2172,11,'#fb8e4c');
    box(0,33,2172,61,'#38536a');box(0,34,2172,6,'#69889b');
    box(0,110,2172,51,'#1b3449');box(0,110,2172,6,'#576475');
    for(let x=0;x<2172;x+=362){
        box(x+10,36,5,60,ink);box(x+15,36,4,57,'#71879b');
        for(let u of [32,350]){dot(x+u,64,8,ink);dot(x+u,62,5,'#a9a6a0')}
        box(x+73,117,8,44,ink);box(x+83,117,4,44,'#495568');
        if(x%1086===0)for(let u=0;u<3;u++)at(x+142+u*34,48,1,0,()=>pathArt('M0 0H19L34 18L19 36H0L14 18Z','#b0c7c3'));
        for(let j=0;j<18;j++)box(x+rand()*330,rand()*14,rand()*24,2,'#ffc27b');
    }
    save('Art/City Rooftops/Roof coping');
}
function bay(kind){
    start(160,128);
    const cap=kind==='Capped bay', blank=kind==='Blank bay', vent=kind==='Dock grille';
    const wall='#ffdcac', shadow='#b77e71', sill='#ffebbc', frame='#3f556a';
    box(0,0,160,128,wall);
    for(let j=0;j<8;j++){
        box(0,j*16,160,1,'#edb68e');
        for(let i=-1;i<4;i++){
            let x=i*40+j%2*20;
            box(x,j*16,1,16,'#edb68e');
            if(rand()>.77)box(x+1,j*16+1,39,15,'#f7d29f');
        }
    }
    box(0,0,7,128,'#edb38b');box(7,0,4,128,sill);
    if(cap){
        pathArt('M0 0H160V29L0 20Z',shadow);box(0,0,160,10,frame);box(0,10,160,4,'#df895e');
    }
    if(kind==='End bay'){
        box(0,0,13,128,frame);box(0,0,5,128,'#738395');box(0,67,16,7,frame);
    }
    const win=(x,y,w,h)=>{
        at(x,y,1,0,()=>{
            pathArt('M0 0H'+w+'L'+(w+13)+' 13V'+(h+13)+'H8Z',shadow);
            box(-5,-6,w+10,h+9,sill);box(0,0,w,h,frame);box(5,5,w-10,h-10,'#458498');
            if(vent)for(let j=8;j<h-4;j+=8){box(5,j,w-10,5,frame);box(5,j-1,w-10,2,'#b2c9c0')}
            else {
                pathArt('M5 5H'+(w-5)+'V16L5 '+(h-6)+'Z','#81babe');
                pathArt('M5 5H'+w*.8+'L5 '+h*.61+'Z','#f4dbb1');
                box(5,5,w-10,8,'#20324a99');box(w*.5-2,3,4,h-4,frame);box(3,h*.37,w-5,4,frame);
            }
            box(-8,h,w+16,5,sill);box(-8,h+5,w+16,4,frame);
        });
    };
    if(blank){
        box(43,26,85,76,shadow);box(46,30,82,72,'#dd8067');
        for(let i=0;i<3;i++)at(52+i*22,46,1,0,()=>pathArt('M0 0H14L30 20L14 40H0L15 20Z',sill));
    }else if(kind==='Double bay'){win(38,21,37,73);win(97,21,37,73)}
    else if(vent)win(34,29,97,58);
    else win(44,cap?34:19,77,cap?58:74);
    save('Art/Urban Comic/'+kind);
}
sky();skyline();coping();
start(256,256);
box(0,0,256,256,'#bb8374');
for(let j=0;j<16;j++)for(let i=-1;i<8;i++){
    const x=32*i+j%2*16,y=j*16;
    box(x,y,31,15,['#db9d81','#dca386','#deaa8c','#e2ad8f'][Math.floor(rand()*4)]);
    box(x,y,30,1,'#efba9a');
}
save('Art/City Rooftops/Brick infill');
for(const kind of ['Wide bay','Capped bay','Dock grille','End bay','Blank bay','Double bay'])bay(kind);
