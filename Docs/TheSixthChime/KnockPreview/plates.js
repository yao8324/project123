// Original inserts for the illustrated story. All composition coordinates in page units.
function card(){
 r(0,0,600,600,P)
 for(let j=0;j<115;j++)line(j*9,-12,j*9-560,580,'#c9c0a8',1)
 r(25,25,550,550,P);r(33,33,534,534,I);r(36,36,528,528,P)
 for(let x of [53,547])for(let y of [53,547])circle(x,y,5,A,I,2)
}
function timepiece(done){
 card();at(300,300);for(let [radius,col] of [[240,I],[231,A],[224,I],[206,D],[197,I],[157,P],[151,I]])circle(0,0,radius,col);
 for(let i=0;i<60;i++){save();g.rotate(i*Math.PI/30);line(0,-190,0,i%5?-180:-163,i%5?P:A,i%5?2:8);end()}
 for(let [angle,len] of [[done?180.5:179.5,109],[done?6:-6,162]]){save();g.rotate(angle*Math.PI/180);path('M0 -'+len+' L7 -43L3 26H-3L-7 -43Z',H,null);end()}
 circle(0,0,12,A);circle(0,0,5,I);if(!done)path('M-114 -222L-67 -129L-79 -109L-38 -81L-32 -31L-16 -17M-68 -129L-111 -140L-144 -177',null,P,3);end()
}
function anchors(){
 r(0,0,600,600,I);for(let i=0;i<16;i++){g.beginPath();g.ellipse(300,300,295-i*14,295-i*14,0,0,7);g.strokeStyle=i%3?D:'#907455';g.lineWidth=2;g.stroke()}
 for(let j=0;j<3;j++){at(300,300);g.rotate(j*2*Math.PI/3);
 for(let i=0;i<5;i++){g.beginPath();g.ellipse(0,-58-33*i,i%2?7:16,23,0,0,7);g.strokeStyle=P;g.lineWidth=5;g.stroke()}
 path('M0 -265L30 -206L0 -157L-30 -206Z',A,B,6);path('M0 -252L14 -206L0 -184Z',P,null);end()}
 circle(300,300,59,I,A,7);circle(300,300,39,B,P,2);glow(300,300,90,.74)
}
function bridge(){
 card();at(300,400);line(-210,4,212,4,I,5);
 path('M-204 0L-50 -115L52 -115L206 0L161 0L28 -76L-25 -76L-166 0Z',S,I,5);
 path('M-204 0L-55 -123L62 -123L206 0L185 0L44 -99L-40 -99L-174 0Z',H,I,4);
 for(let j=0;j<8;j++)line(50+j*18,-118+j*14,37+j*18,-99+j*13,I,1)
 circle(0,-187,64,A,I,6);circle(0,-187,49,A,I,2);path('M0 -223L10 -195L35 -187L9 -179L0 -155L-10 -179L-35 -187L-10 -195Z',I);path('M40 -241L31 -217L61 -221',P,I,3);end()
}
function signal(){
 r(0,0,600,600,D);for(let i=0;i<60;i++)line(0,i*10,600,i*10,I,1);
 for(let i=0;i<4;i++)circle(300,300,200-38*i,I,i%2?S:A,2);
 for(let i=-24;i<=24;i++){let n=6+Math.abs(Math.sin(i*39)*Math.cos(i*.21))*(164-6*Math.abs(i));line(300+i*10,300-n,300+i*10,300+n,P,4)}
}
function lamps(n){r(0,0,600,600,D);for(let i=0;i<12;i++)line(i*61,0,i*61,600,I,3);r(0,441,600,159,I);for(let i=0;i<2;i++){line(156+i*285,0,156+i*285,173,I,6);lamp(156+i*285,330,1.72,i<n)}}
function quill(){card();path('M143 451L175 342L352 164L434 240L250 416Z',A,I,6);path('M143 451L235 366M184 343L236 367L250 416',null,I,5);circle(236,366,12,I);path('M322 182L492 12L590 104L417 268Z',I);line(368,203,521,51,A,4);path('M139 453Q123 471 96 482Q212 470 302 490T515 465',null,I,6)}
function plate(name,w,h){
 c.width=w*2;c.height=h*2;g.scale(2,2);g.lineJoin='round';g.lineCap='round'
 const art={face:()=>portrait(4),blink:()=>portrait(5.5),door:()=>door(5),scratch:()=>door(12.7),note:()=>register(14),tap:()=>{at(0,-20);hand(10);end()},pen:()=>{at(0,-20);hand(9);end()},clock:()=>timepiece(false),dawn:()=>timepiece(true),anchors,bridge,signal,one:()=>lamps(1),two:()=>lamps(2),quill,manual:()=>{at(-255,-23,.9);book(0);end()}}
 if(art[name])art[name]();else scene(name);return c.toDataURL().split(',')[1]
}
