(() => {
    'use strict';
    const root = document.documentElement;
    const themeButtons = document.querySelectorAll('[data-theme-toggle]');
    const syncTheme = () => themeButtons.forEach(b => { const dark = root.dataset.theme === 'dark'; b.setAttribute('aria-label', dark ? 'Switch to light mode' : 'Switch to dark mode'); b.setAttribute('aria-pressed', String(dark)); });
    syncTheme();
    themeButtons.forEach(b => b.addEventListener('click', () => { const theme = root.dataset.theme === 'dark' ? 'light' : 'dark'; root.dataset.theme = theme; try { localStorage.setItem('labsphere-theme', theme); } catch {} syncTheme(); }));
    const nav = document.getElementById('publicNav');
    const menu = document.querySelector('[data-menu-toggle]');
    const closeMenu = () => { nav?.classList.remove('is-open'); menu?.setAttribute('aria-expanded', 'false'); };
    menu?.addEventListener('click', () => menu.setAttribute('aria-expanded', String(nav?.classList.toggle('is-open') ?? false)));
    nav?.querySelectorAll('a').forEach(a => a.addEventListener('click', closeMenu));
    const shell = document.querySelector('.app-shell');
    const sidebar = document.getElementById('appSidebar');
    const sidebarToggle = document.querySelector('[data-sidebar-toggle]');
    const small = matchMedia('(max-width: 900px)');
    const setSidebarState = () => { const visible = small.matches ? shell?.classList.contains('sidebar-open') : !shell?.classList.contains('sidebar-collapsed'); sidebarToggle?.setAttribute('aria-expanded', String(!!visible)); if(sidebar) sidebar.inert = !visible; };
    try { if (localStorage.getItem('labsphere-sidebar') === 'collapsed') shell?.classList.add('sidebar-collapsed'); } catch {}
    setSidebarState();
    const closeSidebar = () => { shell?.classList.remove('sidebar-open'); setSidebarState(); };
    sidebarToggle?.addEventListener('click', () => { if (small.matches) shell?.classList.toggle('sidebar-open'); else { shell?.classList.toggle('sidebar-collapsed'); try { localStorage.setItem('labsphere-sidebar', shell?.classList.contains('sidebar-collapsed') ? 'collapsed' : 'expanded'); } catch {} } setSidebarState(); });
    document.querySelector('[data-sidebar-close]')?.addEventListener('click', () => { closeSidebar(); sidebarToggle?.focus(); });
    small.addEventListener('change', closeSidebar);
    document.querySelectorAll('[data-password-toggle]').forEach(button => button.addEventListener('click', () => { const input = button.parentElement.querySelector('input'); if (!input) return; const reveal = input.type === 'password'; input.type = reveal ? 'text' : 'password'; button.setAttribute('aria-label', reveal ? 'Hide password' : 'Show password'); button.setAttribute('aria-pressed', String(reveal)); }));
    document.querySelectorAll('form[data-confirm]').forEach(form => form.addEventListener('submit', e => { if (!window.confirm(form.dataset.confirm)) e.preventDefault(); }));
    document.addEventListener('keydown', e => { if (e.key === 'Escape') { if (nav?.classList.contains('is-open')) { closeMenu(); menu?.focus(); } if (shell?.classList.contains('sidebar-open')) { closeSidebar(); sidebarToggle?.focus(); } document.querySelectorAll('.profile-menu[open]').forEach(d => { d.open=false; d.querySelector('summary')?.focus(); }); } });
    document.addEventListener('click', e => document.querySelectorAll('.profile-menu[open]').forEach(d => { if (!d.contains(e.target)) d.open=false; }));
})();

// Scientific toolkit: explicit inputs and unit-labelled results, no remote services.
(() => {
    document.querySelectorAll('[data-print]').forEach(b => b.addEventListener('click', () => window.print()));
    document.querySelectorAll('[data-calculator]').forEach(card => {
        const output = card.querySelector('output');
        card.querySelector('[data-calculate]').addEventListener('click', () => {
            const inputs = [...card.querySelectorAll('[data-value]')];
            const values = inputs.map(i => i.value.trim() === '' ? NaN : Number(i.value));
            if (values.some(v => !Number.isFinite(v) || v < 0)) { output.textContent = 'Enter valid non-negative values.'; return; }
            const [a,b,c] = values; let result, unit;
            switch(card.dataset.calculator) {
                case 'molarity': if (b <= 0 || c <= 0) return output.textContent='Molar mass and volume must be positive.'; result=a/(b*c); unit='mol/L'; break;
                case 'dilution': if(a<=0||b>a||c<=0) return output.textContent='Stock concentration and volume must be positive; target cannot exceed stock.'; result=b*c/a; unit='mL of stock'; break;
                case 'yield': if(b<=0) return output.textContent='Theoretical mass must be positive.'; result=100*a/b; unit='%'; break;
                case 'moles': if(b<=0) return output.textContent='Molar mass must be positive.'; result=a/b; unit='mol'; break;
                case 'stoichiometry': if(b<=0||c<=0) return output.textContent='Coefficients must be positive.'; result=a*c/b; unit='mol'; break;
                case 'conversion': result=a*1000; unit='mg'; break;
            }
            output.textContent=Number.isFinite(result)?`${Number(result.toPrecision(8))} ${unit}`:'Result outside numeric range.';
        });
    });
})();

(() => {
 const svg=document.querySelector('#moleculeSketch'); if(!svg)return;
 const q=(s)=>document.querySelector(s), ns='http://www.w3.org/2000/svg';
 const atoms=[],bonds=[],history=[];let selected=null;
 const message=t=>q('[data-sketch-status]').textContent=t;
 const element=(name,attrs,parent,text)=>{const e=document.createElementNS(ns,name);Object.entries(attrs).forEach(([k,v])=>e.setAttribute(k,String(v)));if(text)e.textContent=text;parent.append(e);return e;};
 const backup=()=>history.push(JSON.stringify({atoms,bonds}));
 function render(){const b=q('[data-sketch-bonds]'),a=q('[data-sketch-atoms]');b.replaceChildren();a.replaceChildren();bonds.forEach(({from,to,order})=>{const p=atoms[from],r=atoms[to],dx=r.x-p.x,dy=r.y-p.y,len=Math.hypot(dx,dy)||1;for(let i=0;i<order;i++){const off=(i-(order-1)/2)*5;element('line',{x1:p.x-dy/len*off,y1:p.y+dx/len*off,x2:r.x-dy/len*off,y2:r.y+dx/len*off,class:'sketch-bond'},b);}});atoms.forEach((p,i)=>{element('circle',{cx:p.x,cy:p.y,r:17,class:'sketch-atom'+(selected===i?' chosen':''),'data-atom':i},a);element('text',{x:p.x,y:p.y,class:'sketch-text'},a,p.symbol);element('text',{x:p.x,y:p.y+28,class:'sketch-number'},a,String(i+1));});}
 function place(x,y){if(!Number.isFinite(x)||!Number.isFinite(y)||x<20||x>620||y<20||y>320)return message('Choose coordinates within X 20–620 and Y 20–320.');if(atoms.length>=60)return message('Maximum 60 atoms.');if(atoms.some(p=>Math.hypot(p.x-x,p.y-y)<34))return message('Place atoms further apart.');backup();atoms.push({x,y,symbol:q('[data-sketch-element]').value});selected=null;render();message(`Atom ${atoms.length} added.`);}
 function connect(from,to){if(!Number.isInteger(from)||!Number.isInteger(to)||from===to||!atoms[from]||!atoms[to])return message('Select two distinct existing atom numbers.');backup();const order=Number(q('[data-sketch-order]').value);const current=bonds.find(b=>(b.from===from&&b.to===to)||(b.from===to&&b.to===from));if(current)current.order=order;else bonds.push({from,to,order});selected=null;render();message('Bond updated. Check chemical validity independently.');}
 svg.addEventListener('click',e=>{if(q('[data-sketch-mode]').value==='bond'){const id=e.target.getAttribute('data-atom');if(id===null)return;const i=Number(id);if(selected===null){selected=i;render();message(`Atom ${i+1} selected. Choose another atom.`);}else connect(selected,i);}else{const pt=svg.createSVGPoint();pt.x=e.clientX;pt.y=e.clientY;const p=pt.matrixTransform(svg.getScreenCTM().inverse());place(p.x,p.y);}});
 q('[data-sketch-place]').addEventListener('click',()=>place(Number(q('[data-sketch-x]').value),Number(q('[data-sketch-y]').value)));
 q('[data-sketch-connect]').addEventListener('click',()=>connect(Number(q('[data-sketch-from]').value)-1,Number(q('[data-sketch-to]').value)-1));
 q('[data-sketch-clear]').addEventListener('click',()=>{backup();atoms.length=0;bonds.length=0;selected=null;render();message('Drawing cleared.');});
 q('[data-sketch-undo]').addEventListener('click',()=>{if(!history.length)return;const old=JSON.parse(history.pop());atoms.splice(0,atoms.length,...old.atoms);bonds.splice(0,bonds.length,...old.bonds);selected=null;render();message('Previous drawing restored.');});
})();

// Browser assistance only; MVC and services remain authoritative.
(() => {
  document.querySelectorAll('input[data-val],textarea[data-val],select[data-val]').forEach(field=>{
    if(field.type==='hidden'||field.type==='checkbox'||field.readOnly||field.disabled)return;
    if(field.dataset.valRequired)field.required=true;
    if(field.dataset.valLengthMax && ['text','email','password','search','textarea','tel','url'].includes(field.type))field.maxLength=Number(field.dataset.valLengthMax);
    if(field.type==='number'){if(field.dataset.valRangeMin)field.min=field.dataset.valRangeMin;if(field.dataset.valRangeMax)field.max=field.dataset.valRangeMax;}
    const clear=()=>{field.setCustomValidity('');};
    field.addEventListener('input',clear);
    field.addEventListener('invalid',()=>{if(field.validity.badInput)field.setCustomValidity('Enter a valid number.');});
  });
})();
