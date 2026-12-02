const theme=document.getElementById('theme');
theme?.addEventListener('click',()=>{
  const next=document.documentElement.dataset.bsTheme==='dark'?'light':'dark';
  document.documentElement.dataset.bsTheme=next;
  try{localStorage.setItem('campus-theme',next);}catch{}
  document.dispatchEvent(new Event('themechange'));
});
const menu=document.getElementById('menu');
menu?.addEventListener('click',()=>menu.setAttribute('aria-expanded',String(document.body.classList.toggle('menu-open'))));
document.addEventListener('keydown',e=>{if(e.key==='Escape'){document.body.classList.remove('menu-open');menu?.setAttribute('aria-expanded','false');}});
document.querySelectorAll('form[data-confirm]').forEach(f=>f.addEventListener('submit',e=>{if(!confirm(f.dataset.confirm))e.preventDefault();}));
document.querySelector('.notice button')?.addEventListener('click',e=>e.currentTarget.parentElement.remove());
const stage=document.querySelector('#stage');
function validateStage(){
 if(!stage)return;
 document.querySelector('#remarks').required=['Rejected','Resolved'].includes(stage.value);
 document.querySelector('#dept').required=['Assigned','InProgress'].includes(stage.value);
}
stage?.addEventListener('change',validateStage);
validateStage();