// Can somebody with a large thing walk up? Embrace.Press against the slope of the hall (5.4 over 9.5) and the steps of the bath (0.25 by 0.34, five), with the bounds of the models. node carry.js
const G={Skeleton:[1.167,.221,.78],'Golden chair':[1.094,.289,1],'Golden clock':[1.278,.147,1.15],'Bust of the host':[.589,.115,.32]},B={Driver:[1.4,.34],Nerd:[1.76,.22],Tourist:[1.25,.22],Bro:[1.57,.32]};
for(const now of[0,1])for(const b in B){const[eye,r]=B[b],row=[];for(const g in G){const[h,e,top]=G[g];
 const low=now?Math.max(.1,eye-.14-top):Math.max(.1,Math.min(eye-.06,eye-.35+h/2)-h),far=now?Math.max(r,.32)+.06+e:r+.1+e,needs=far+e,under=low+h/2-.42*h;
 // How far the thing may go before the ground reaches it; the feet stand on the slope below the body's own rounding.
 const slope=needs-under/(5.4/9.5);row.push(g+' under '+under.toFixed(2)+' hall '+(slope>.12?'STUCK':'goes')+' '+slope.toFixed(2)+', bath '+(needs-under/(.25/.34)>.12?'STUCK':'goes'))}
 console.log(now?'now   ':'before',b,'|',row.join(' | '))}
// The real treads of the bath, over every place of the feet on the way up: the highest riser within what may still press (Gives 0.12). With the fix nothing below 0.8 presses.
let most=0;for(const b in B)for(const g in G){const r=B[b][1],e=G[g][1],reach=Math.max(r,.32)+.06+2*e-.12;for(let x=-1.5;x<1.7;x+=.01){
 const floor=x<0?0:Math.min(5,Math.floor((x+r)/.34)+1)*.25;let high=0;for(let i=0;i<5;i++)if(i*.34-x<=reach)high=(i+1)*.25;most=Math.max(most,high-(x<0?(x+r>0?0:0):floor))}}
let slope=0;for(const b in B)for(const g in G)slope=Math.max(slope,(Math.max(B[b][1],.32)+.06+2*G[g][1]-.12)*5.4/9.5);
console.log('highest that presses above the feet: bath',most.toFixed(2),'hall',slope.toFixed(2),'; must stay below 0.80');
