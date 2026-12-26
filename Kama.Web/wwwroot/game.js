'use strict';
const byId=id=>document.getElementById(id);
const form=byId('game'), action=byId('action'), cancel=byId('cancel');
const label=byId('status'), scene=byId('scene'), bob=byId('bob');
let state=form.dataset.state || 'Idle', id=form.dataset.id || '',
    sequence=Number(form.dataset.seq), deadline=performance.now()+Number(form.dataset.wait),
    busy=false, held=false, timer, stopped=false;
function gear(){
    for(const [element,name] of [['rod','rod'],['float','floatId']]){
        const field=form.elements[name];
        if(!field?.options.length) continue;
        if(state==='Idle' && localStorage[name] && [...field.options].some(o=>o.value===localStorage[name])) field.value=localStorage[name];
        byId(element).src='/images/'+field.selectedOptions[0].dataset.key+'.webp';
    }
}
for(const field of form.querySelectorAll('select')){
    if(state==='Idle' && [...field.options].some(o=>o.value===localStorage[field.name])) field.value=localStorage[field.name];
    field.onchange=()=>{localStorage[field.name]=field.value;gear()};
}
gear();
function drawLine(){
    const rod=byId('rod').getBoundingClientRect();
    const float=byId('float').getBoundingClientRect();
    const box=scene.getBoundingClientRect();
    if(!rod.width || !float.width) return;
    const x=rod.right-box.left-rod.height*.16;
    const y=rod.top-box.top+10;
    const end=float.left-box.left+float.width/2;
    const top=float.top-box.top;
    byId('line').firstElementChild.setAttribute('d',
        'M '+x+' '+y+' Q '+((end+x)/2)+' '+(top-12)+' '+end+' '+top);
}
byId('rod').onload=byId('float').onload=drawLine;
new ResizeObserver(drawLine).observe(scene);
scene.onclick=e=>{
    if(state!=='Idle') return;
    const rect=scene.getBoundingClientRect();
    const y=(e.clientY-rect.top)/rect.height;
    const line=Number(form.dataset.line);
    if(y<line) return;
    bob.style.left=Math.min(92,Math.max(8,100*(e.clientX-rect.left)/rect.width))+'%';
    bob.style.top=Math.min(92,100*y)+'%';
    const value=Math.round(100-40*(y-line)/(1-line));
    form.elements.distance.value=value;
    byId('distance').value=value/100;
    drawLine();
};
function render(){
    clearTimeout(timer);
    if(stopped || document.hidden) return;
    if(state==='PendingChoice'){label.textContent='Улов на берегу!';return}
    if(!action){label.textContent='Пополните запас наживки';return}
    for(const field of form.querySelectorAll('select')) field.disabled=state!=='Idle';
    cancel.hidden=state==='Idle';
    bob.className=state;
    if(state==='Waiting'){
        const wait=deadline-performance.now();
        label.textContent=wait>0?'Ждём поклёвку…':'Клюёт! Подсекай!';
        action.textContent=wait>0?'Снять снасть':'Подсечь!';
        bob.classList.toggle('bite',wait<=0);
        if(wait < -2050){send('Tick');return}
        timer=setTimeout(render,wait>0?wait+15:2100+wait);
    }else if(state==='Reeling'){
        label.textContent='Удерживай и отпускай';
        action.textContent=held?'Отпусти, чтобы ослабить':'Тянуть · удерживай';
        if(held || Number(byId('distance').value)<1 || Number(byId('tension').value)>0)
            timer=setTimeout(()=>send(held?'Pull':'Rest'),150);
    }else{
        action.textContent='Забросить';
    }
}
async function send(command){
    if(busy||stopped) return;
    busy=true;
    clearTimeout(timer);
    const data=new FormData(form);
    data.set('command',command);
    if(id) data.set('id',id);
    data.set('sequence',String(sequence));
    try{
        const response=await fetch(form.getAttribute('action'),{method:'POST',body:data});
        if(!response.ok || response.redirected){
            throw Error(response.status===400 || response.status===409 ? (await response.text()).slice(0,120) : 'Обновите страницу для продолжения.');
        }
        const value=await response.json();
        state=value.state;id=value.id;sequence=value.sequence;
        if(['PendingChoice','Completed'].includes(state)){stopped=true;location.reload();return}
        deadline=performance.now()+value.wait;
        byId('distance').value=value.distance;
        byId('tension').value=value.tension;
        if(['Missed','Escaped','Cancelled'].includes(state)){
            label.textContent=state==='Missed'?'Не успели подсечь':state==='Escaped'?'Рыба сорвалась':'Заброс отменён';
            state='Idle';held=false;id='';sequence=0;
        }
        busy=false;
        if(state==='Reeling'){
            bob.style.top=(88-23*value.distance)+'%';
            drawLine();
        }
        if(state==='Reeling' && ((command==='Pull'&&!held)||(command==='Rest'&&held))) {
            send(held?'Pull':'Rest');return;
        }
        render();
    }catch(error){
        busy=false;
        label.textContent=error.message || 'Ошибка соединения';
        if(state==='Reeling') stopped=true;
    }
}
function press(){
    if(state==='Idle') send('Start');
    else if(state==='Waiting') send('Hook');
    else if(state==='Reeling'&&!held){held=true;send('Pull')}
}
function release(){
    if(held){held=false;if(state==='Reeling') send('Rest')}
}
if(action){
    action.onpointerdown=e=>{if(e.button===0){action.setPointerCapture(e.pointerId);press()}};
    action.onpointerup=action.onpointercancel=release;
    action.onclick=e=>{if(e.detail===0 && !held) press()};
    cancel.onclick=()=>send('Cancel');
    window.onkeydown=e=>{
        if(e.code!=='Space'||e.target.tagName==='SELECT'||e.target===cancel)return;
        e.preventDefault();if(!e.repeat)press();
    };
    window.onkeyup=e=>{if(e.code==='Space'){e.preventDefault();release()}};
    window.onblur=release;
}
for(const button of form.querySelectorAll('[data-choice]')) button.onclick=()=>send(button.dataset.choice);
form.onsubmit=e=>e.preventDefault();
document.addEventListener('visibilitychange',()=>{
    if(document.hidden){clearTimeout(timer);release()}
    else if(!busy)render();
});
window.addEventListener('pagehide',()=>{stopped=true;clearTimeout(timer)});
window.addEventListener('pageshow',e=>{if(e.persisted)location.reload()});
render();

