// Wide panels for the 55 narrative beats, in the same ink as the close-ups.
function stacks(warm=false){
 r(0,0,750,500,warm?'#b78b60':D)
 for(let i=0;i<27;i++){let x=i*32;line(350,218,x,490,I,1)}
 for(let i=1;i<9;i++)line(0,240+i*i*4,750,240+i*i*4,I,2)
 for(let i=-1;i<=1;i++){
  at(353+i*157,52,1);path('M-66 276V70Q-66 30 0 -15Q66 30 66 70V276Z',warm?H:S,I,9);
  for(let j=-1;j<=1;j++)line(j*32,13+Math.abs(j*23),j*32,275,I,5);
  for(let j=0;j<4;j++)line(-65,66+j*56,65,66+j*56,I,4);
  path('M-64 141Q-57 75 0 37Q57 75 64 141M-64 86Q-60 59 -34 39M64 86Q60 59 34 39',null,I,5);end()
 }
 for(let j of [0,1]){at(j*706,0);if(j)g.scale(-1,1);
 for(let i=0;i<3;i++){let x=i*76;path('M'+x+' -20L'+(x+73)+' 0V'+(440-i*41)+'L'+x+' '+(478-i*41)+'Z',I,B);
 for(let k=0;k<6;k++){let y=412-i*41-k*(73-i*7)
 for(let a=0;a<7;a++){let top=y-21-(a*7+k*13+i*5)%27;r(x+a*9+2,top,7,y-top,[D,'#704637','#535049','#754e38'][Math.floor((k+a+i)%4)]);r(x+a*9+3,top+5,5,2,S)}
 line(x,y+4,x+67,y+4,A,2)}
 r(x+65,0,9,443-i*41,B);line(x+67,0,x+67,436-i*41,'#766350',2)}
 end()}
 path('M213 487L310 330H393L500 487Z',warm?'#b95536':I,null);
 for(let x of [258,448]){line(x,0,x,156,I,5);lamp(x,179,.49,true)}
 if(warm)glow(347,173,340,.46)
}
function tower(broken){
 r(0,0,721,482,broken?D:P);circle(433,157,123,broken?'#ea9855':H);
 for(let y=0;y<12;y++)line(0,60+y*20,165+y*12,55+y*20,S,1)
 for(let j=0;j<32;j++){let a=j*29,h=238+(j*71)%139;path('M'+a+' 490V'+h+'l18 -46 18 46V490Z',D,I,2)}
 at(340,0);path('M-151 489L-137 237L-118 112L-86 218L-76 104L-44 83L0 -12L43 84L78 103L83 221L119 110L137 236L154 489Z',I,B,5)
 for(let x of [-115,-62,62,115]){line(x,232,x,481,S,2);r(x-7,268,14,64,A)}
 for(let j=0;j<2;j++){r(-77,100+124*j,154,7,S);r(-80,111+124*j,160,3,A)}
 circle(0,168,51,P,A,6);circle(0,168,44,P,I,2);line(0,168,-19,142,I,5);line(0,168,0,205,I,4)
 path('M-41 431V322Q-39 291 0 262Q39 291 41 322V431Z',D,S,4);end();
 path('M0 375L226 350L330 404L465 379L717 310V490H0Z',B);
 if(broken){path('M526 -10L437 116L449 135L336 211L352 250L192 416L310 244L304 200L418 127L411 104Z',A,B,3);path('M418 121L316 68L241 83L182 35M326 214L462 259L518 218L605 229',null,H,4);glow(325,210,140,.55)}
}
function warrior(kind){
 r(0,0,740,500,kind==2?P:D);at(351,209);
 for(let i=0;i<27;i++){let v=i*.232;line(Math.cos(v)*141,Math.sin(v)*141,Math.cos(v)*501,Math.sin(v)*501,kind==2?S:I,i%3?1:5)}
 circle(0,-11,183,I,A,4);circle(0,-11,166,I,P,2);
 let armor=kind==2?'#ded0ad':kind==1?'#645049':D;
 path('M-324 300L-275 147L-104 76L-54 64H66L111 82L265 138L332 307Z',I,B,8);
 for(let side of [-1,1]){save();g.scale(side,1);
 path('M47 92Q150 175 261 91L248 135L311 165L268 175L321 232Q164 249 47 162Z',armor,B,8);
 path('M82 133Q155 190 267 155M128 168Q185 205 278 192',null,kind==2?I:A,4)
 path('M0 197L163 120L126 217L0 286Z',armor,B,7);line(6,215,130,157,A,4);
 if(kind==2)path('M71 16L113 -47L252 -152L188 -32L231 -41L124 70L69 96Z',P,I,7);end()}
 if(!kind){
 path('M-184 109Q-129 28 -125 -74L-86 -159L-5 -197L100 -128L157 62L194 143L78 109L-5 157L-85 96Z',D,B,8)
 path('M-130 92Q-95 -81 -19 -151Q78 -103 109 82L33 144L-62 109Z',B,S,3)
 path('M-62 -74Q-2 -123 60 -74L77 -9L44 25L44 63L0 84L-39 59L-44 21L-72 2Z',S,I,4)
 for(let s of [-1,1]){save();g.scale(s,1);path('M8 -7L56 -33L47 0L24 6Z',I);circle(31,-10,6,A);end()}
 path('M0 3L-11 23L9 23Z',I);for(let j=-2;j<=2;j++)line(j*12,40,j*11,63,I,3)
 }else if(kind==1){
 path('M-92 -78L-23 -133L73 -108L91 -21L74 63L29 113L-58 95L-93 29Z','#c5916a',I,6);
 path('M-103 -7L-129 -84L-90 -151L-43 -141L-11 -177L85 -150L110 -70L63 -100L19 -76L-33 -104L-69 -69L-74 19Z',I)
 path('M-73 17L-54 41L-2 23L40 37L70 14L87 81L-10 164L-80 83Z',I)
 path('M-67 -45L-17 -29L-32 -16L-55 -25M7 -31L65 -53L42 -24L16 -19',I)
 path('M-4 -30L-20 13L4 15M-31 56L17 50',null,B,5)
 line(-46,-19,-32,-16,H,4);line(18,-17,36,-20,H,4)
 for(let j=0;j<6;j++)line(-65+23*j,76,-23+6*j,123,S,1)
 }else{
 path('M-110 -78L-57 -147L0 -173L70 -131L105 -80L92 58L0 148L-91 59Z',armor,B,7)
 path('M-87 -39L0 -9L92 -39L72 10L13 31L0 117L-14 30L-67 11Z',B)
 path('M0 -192L22 -72L0 -22L-19 -72Z',A,B,4)
 for(let s of [-1,1])for(let j=0;j<3;j++)line(s*(30+j*15),39-j*5,s*(26+j*15),82-j*10,I,4)
 }
 end()
}
function keeper(light){
 stacks(light);r(0,0,706,466,'#15202b89');at(50,-35,1.06);
 path('M10 523L79 394L245 323L414 347L529 511Z','#7a3e35',I,8);
 path('M203 286L209 227L244 142L400 129L433 208L422 229L448 263L426 272L421 299L409 337L353 357L345 400L266 350Z',P,I,6);
 path('M227 325L159 285Q58 302 108 184Q125 149 177 158Q235 20 378 78Q442 96 445 181L387 138Q355 198 279 229L266 302Z',S,I,7);
 path('M194 216Q223 106 316 98M222 220Q313 184 350 110M109 227Q121 188 178 200M145 257Q115 231 129 222M243 251Q327 203 375 150',null,I,3)
 path('M280 271Q218 191 236 266Q239 303 281 294',P,I,4);
 path('M358 205L401 199M358 223L394 220M362 242L381 246M388 298L419 295',null,I,4);circle(379,222,5,I);
 circle(383,226,29,'#eedca12a',I,4);line(353,224,248,242,I,4);line(411,224,435,220,I,4);
 path('M203 315L380 396L322 466L183 352Z',P,I,5);circle(263,301,9,A,I,3);
 path('M323 524L459 317L606 385L515 530Z',I,B,7);path('M360 511L466 344L578 395L506 504',null,A,4);circle(477,423,27,I,A,4);end()
 if(!light){for(let x of [76,622]){r(x,0,32,480,I);r(x+6,0,4,480,S)}}
}
function consoleDesk(down){
 stacks(false);r(0,0,720,480,'#10202c9a');path('M0 420L243 264L651 264L720 401V490H0Z','#74533f',I,6);
 for(let i=0;i<6;i++)line(0,341+32*i,702,302+i*29,I,2);
 path('M181 378L236 291H475L539 372V414H181Z',I,B,6);r(217,375,285,11,A);
 at(352,347);g.rotate(down?.93:-.63);r(-21,-246,42,243,S);r(-4,-246,17,243,D);line(-23,-246,-23,3,I,5);
 circle(0,-252,48,A,I,8);circle(-13,-268,15,H);end();circle(352,347,42,D,A,6);circle(352,347,18,A,I,5)
}
function openGate(){
 stacks(true);for(let j of [0,1]){at(706*j,0);if(j)g.scale(-1,1);
 path('M-12 -6H145L208 67V410L104 480H0Z',I,B,6);for(let i=0;i<6;i++)line(23+i*29,46,20+i*29,425,D,6);circle(166,247,28,I,A,4);end()}
 glow(353,213,291,.5)
}
function envelope(){
 r(0,0,710,480,D);
 for(let j=0;j<3;j++){at(80+j*116,-20+j*43);g.rotate((j-1)*.16)
 path('M0 0H372V471H0Z',P,I,6);for(let n=0;n<11;n++){line(42,73+n*30,319,73+n*30,S,2);line(54,68+n*30,70+n%3*40,68+n*30,I,3)}
 circle(247,151,76,'#93512429','#99532790',6);circle(247,153,71,'#00000000','#99532750',2);
 circle(256,333,40,'#954330',I,4);circle(256,333,29,'#954330',A,2);line(237,333,273,333,A,4);line(256,312,256,350,A,4);end()}
}
// New narrative panels: draw the specific event rather than reusing a generic location.
function incidentRecord(burned=false){
 r(0,0,706,466,'#554737');for(let i=0;i<38;i++)line(i*22,0,i*22-92,466,'#42372d',1);
 at(88,34);g.rotate(-.09);
 path('M0 6L448 0L486 369L2 396Z','#b99c70',B,5);
 path(burned?'M13 15L443 10L463 265L431 291L445 320L401 309L386 345L361 326L339 384L13 384Z':'M13 15L443 10L472 371L13 384Z',P,I,4);
 for(let q=0;q<12;q++){let y=66+q*23;line(37,y,384-q%3*24,y,S,1);line(40,y-4,105+q%4*36,y-4,'#75644c',2)}
 if(!burned){circle(295,113,58,'#94613a31','#8f593d80',5);circle(294,113,53,'#00000000','#8f593d60',3);circle(337,155,4,'#8f593d74');
 at(322,263);g.rotate(-.16);circle(0,0,54,'#b1453027','#a74536',6);circle(0,0,41,'#b1453014','#a74536',2);path('M-27 2L-8 20L27 -24',null,'#a74536',9);end()}
 else {at(310,244);circle(0,0,75,P,'#5a614d',2);circle(0,0,59,P,'#5a614d',2);for(let i=0;i<6;i++){g.rotate(Math.PI/3);line(0,-65,0,-48,'#5a614d',3)}path('M-39 39L-7 8L27 36',null,'#43535a',4);end();
 for(let i=0;i<14;i++){let x=352+i*8,y=362-i*8;circle(x,y,6+i%4,'#4f3925');circle(x-3,y-3,2,'#b98243')}
 }
 end();at(646,68,.8);g.rotate(.29);path('M-12 1L8 1L8 255L-12 265Z',B,A,2);path('M-12 265L-2 306L8 255Z',A,I,2);end();
}
function anchoredWell(){
 r(0,0,706,466,D);for(let x of [28,142,564,678]){r(x-23,0,46,466,I);r(x-13,30,8,431,S)}
 for(let n=0;n<11;n++){let y=288+n*n*2.2;line(0,y,706,y,'#52606a',1.5)}
 for(let i=0;i<9;i++)line(353,272,i*89-4,466,I,2);
 at(353,195);path('M-120 99L-80 -76L-38 -111L0 -160L45 -112L87 -32L123 99Z',I,B,7);
 path('M-45 -80Q-8 -123 38 -83L53 -32L14 -3H-18L-51 -38Z',S,B,4);circle(-19,-56,6,A);circle(18,-56,6,A);end();
 for(let [x,y,scale] of [[147,321,1],[551,321,1],[353,385,.73]]){at(x,y,scale);path('M-54 53L-39 6H39L54 53Z',I,A,3);r(-9,-96,18,106,S);path('M0 -161L34 -111L0 -67L-34 -111Z','#89639b',I,5);circle(0,-112,12,'#eeb7ff');line(-19,-107,19,-116,P,2);end();line(x,y-103*scale,353,186,'#b087c9',3)}
}
function gateRelay(){
 stacks(false);r(0,0,706,466,'#17212c52');at(353,0);path('M-143 430V164Q-143 75 0 -4Q143 75 143 164V430Z',I,A,6);
 path('M-107 429V174Q-107 96 0 33Q107 96 107 174V429Z',D,I,4);path('M-106 423L-40 377V145L-102 184Z',B,S,4);path('M107 423L48 363V122L102 176Z',I,A,4);
 glow(0,256,140,.48);for(let i=0;i<7;i++)line(-74+i*24,427,0,362,'#df9144',1.7);end();
 at(502,314,.75);path('M-76 119L-54 -29L-7 -51L35 -27L59 118Z',I,B,5);circle(-5,-79,40,P,I,5);path('M-47 -78Q-55 -129 -6 -122Q34 -117 33 -66L8 -96L-37 -66Z',I);line(-38,-25,-115,48,S,12);lamp(-119,62,.59,true);end();
}
function coreStation(threat){
 r(0,0,706,466,I);for(let s of [-1,1]){at(353,20);g.scale(s,1);path('M-344 434L-329 123L-207 8L-128 125L-130 434Z',D,S,3);line(-276,135,-276,434,I,10);end()}
 circle(353,162,116,B,A,4);circle(353,162,94,B,S,3);for(let i=0;i<12;i++){let a=i*Math.PI/6;line(353+Math.sin(a)*88,162+Math.cos(a)*88,353+Math.sin(a)*111,162+Math.cos(a)*111,A,3)}
 path('M221 396L247 315L464 315L493 392L455 432H250Z','#725740',I,7);r(250,389,206,13,A);path('M276 321L319 254L389 254L434 321Z',D,A,4);
 circle(355,291,23,I,P,3);path('M340 302L349 289L366 275',null,A,5);glow(355,284,84,.42);
 if(threat){at(544,147,.76);path('M-87 78L-54 -28L0 -74L62 -30L100 78L78 269H-68Z',S,I,7);path('M-47 -50L0 -103L46 -51L34 22L0 50L-34 21Z',P,I,5);path('M-34 -27L0 -17L36 -27L18 1L0 37L-19 1Z',I);path('M-66 85L-222 220L-234 197L-82 62Z',A,I,5);end()}
 else{lamp(185,356,.67,true);lamp(527,356,.67,false);for(let i=0;i<3;i++)line(355,292,255+i*100,410,A,2)}
}
function ledgerStroke(finished=false){
 r(0,0,706,466,D);at(40,25);g.rotate(.03);path('M0 10H601V401L309 422L0 401Z','#784d32',B,7);
 path('M15 20Q156 2 302 25Q450 2 583 20L590 378Q448 366 302 402Q154 367 10 378Z',P,I,4);
 line(302,25,302,402,S,5);for(let i=0;i<10;i++){line(42,71+i*29,247-i%3*13,71+i*29,S,1);line(331,71+i*29,545-i%3*15,71+i*29,S,1)}
 const color=finished?'#a76832':'#6d7766';circle(452,214,83,P,color,3);circle(452,214,63,P,color,2);path('M420 250L438 230L461 241L483 211L469 188L497 160',null,color,6);path('M497 160L476 164L495 182Z',color,I,1);
 path('M384 287Q391 265 406 266L414 281L401 291L411 307L383 307Z',A,I,3);
 if(finished){at(119,290);circle(0,0,35,'#95533a30','#99533a',4);path('M-15 0L-3 13L22 -17',null,'#99533a',5);end()}
 end();
}
function dawnDesk(){
 stacks(true);r(0,0,706,466,'#c7a87927');glow(355,136,250,.45);
 at(352,95,.7);circle(0,0,80,I,A,7);circle(0,0,61,P,S,2);line(0,0,3,-47,I,4);line(0,0,0,33,I,5);end();
 path('M110 348L596 348L640 443H67Z','#7b5037',I,5);lamp(177,306,.84,true);lamp(257,306,.84,true);
 at(418,359,.7);path('M-146 -23L-12 -40L0 -29L24 -42L153 -19L181 67L13 86L-10 76L-178 65Z',P,I,4);line(0,-28,0,76,S,4);for(let i=0;i<5;i++){line(-135,-2+i*11,-20,-14+i*11,S,2);line(24,-14+i*11,142,-1+i*11,S,2)}end();
}

function scene(id){
 switch(id){
 case 'repeatedRecord':incidentRecord(false);break;case 'burnedManual':incidentRecord(true);break;
 case 'anchorWell':anchoredWell();break;case 'gateRelay':gateRelay();break;
 case 'coreDais':coreStation(false);break;case 'coreDanger':coreStation(true);break;
 case 'lastStroke':ledgerStroke(false);break;case 'ledgerSigned':ledgerStroke(true);break;case 'dawnDesk':dawnDesk();break;
 case 'hall':stacks();break;case 'home':stacks(true);break;case 'tower':tower(false);break;case 'quake':tower(true);break;
 case 'lich':warrior(0);break;case 'warden':warrior(1);break;case 'knight':warrior(2);break;
 case 'keeper':keeper(false);break;case 'saved':keeper(true);break;
 case 'lever':consoleDesk(false);break;case 'pull':consoleDesk(true);break;
 case 'open':openGate();break;case 'reports':envelope();break;
 case 'chief':at(49,-60,1.4);portrait(0);end();break;
 case 'dark':at(0,-123,1.18);lamps(0);end();break;
 case 'seal':r(0,0,706,466,D);at(347,226);for(let i=0;i<4;i++)circle(0,0,224-i*19,I,i%2?P:A,3);for(let j=0;j<6;j++){g.rotate(Math.PI/3);path('M0 -168L71 -33L0 -86L-71 -33Z',D,A,3);circle(0,-134,7,H)}end();glow(347,226,188,.51);break;
 case 'shelf':stacks(true);r(45,245,620,260,I);for(let i=0;i<15;i++){let ht=155-i%4*12;let x=72+i*38;r(x,428-ht,35,ht,[D,'#944d38','#836044'][i%3]);for(let y of [442-ht,455-ht,405])r(x+4,y,27,3,A)}r(41,432,618,9,A);break;
 }
}
