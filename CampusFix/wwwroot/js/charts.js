const data=JSON.parse(document.querySelector('#chart-data').textContent);
const charts=[];
function draw(){
 charts.splice(0).forEach(c=>c.destroy());
 if(!window.Chart){
   document.querySelectorAll('.chartbox').forEach(el=>{el.hidden=true;if(el.nextElementSibling)el.nextElementSibling.open=true;});return;
 }
 Chart.defaults.color=getComputedStyle(document.body).getPropertyValue('--muted').trim();
 charts.push(new Chart(document.getElementById('trend'),{type:'line',data:{labels:data.months.map(x=>x.label),datasets:[{label:'Complaints',data:data.months.map(x=>x.count),borderColor:'#268267',backgroundColor:'#57a78633',pointRadius:4,tension:.3,fill:true}]},options:{responsive:true,maintainAspectRatio:false,plugins:{legend:{display:false}},scales:{y:{beginAtZero:true,ticks:{precision:0}}}}}));
 const ring=document.getElementById('categories');
 if(ring)charts.push(new Chart(ring,{type:'doughnut',data:{labels:data.categories.map(x=>x.label),datasets:[{data:data.categories.map(x=>x.count),backgroundColor:['#16735a','#f2a563','#8b83c5','#73a9ab','#b96e83','#668fc1','#bd995f','#9aaf7a']}]},options:{responsive:true,maintainAspectRatio:false,cutout:'73%',plugins:{legend:{position:'right',labels:{usePointStyle:true,boxWidth:8}}}}}));
}
draw();document.addEventListener('themechange',draw);