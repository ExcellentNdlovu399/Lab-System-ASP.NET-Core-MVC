(() => {
    'use strict';
    const form = document.getElementById('aiComposer');
    if (!form) return;
    const $ = id => document.getElementById(id);
    const scope = $('aiScope'), mode = $('aiMode'), question = $('aiQuestion'), progress = $('aiProgress');
    const send = $('aiSend'), stop = $('aiStop'), messages = $('aiMessages'), upload = $('aiUpload');
    const status = $('uploadStatus'), list = $('aiFileList'), error = $('aiClientError'), provider = $('aiProvider');
    let selected = [], current = null;
    const raw = new WeakMap();
    const element = (tag, cls, text) => {
        const node = document.createElement(tag);
        if (cls) node.className = cls;
        if (text !== undefined) node.textContent = text;
        return node;
    };
    // Small, deliberately safe Markdown subset. All model strings are text nodes, never raw HTML.
    function inline(node, text) {
        const parts = text.split(/(`[^`\n]+`|\*\*[^*\n]+\*\*|\*[^*\n]+\*)/g);
        for (const part of parts) {
            if (part.startsWith('**') && part.endsWith('**') && part.length > 4) node.append(element('strong','',part.slice(2,-2)));
            else if (part.startsWith('`') && part.endsWith('`') && part.length > 2) node.append(element('code','',part.slice(1,-1)));
            else if (part.startsWith('*') && part.endsWith('*') && part.length > 2) node.append(element('em','',part.slice(1,-1)));
            else node.append(document.createTextNode(part));
        }
    }
    function codeBlock(language, lines) {
        const wrapper=element('div','ai-code-block'), toolbar=element('div','ai-code-toolbar');
        const codeText=lines.join('\n'), label=element('span','',language||'Code');
        const copy=element('button','btn secondary small','Copy code'); copy.type='button';
        copy.addEventListener('click',async()=>{try{await navigator.clipboard.writeText(codeText);copy.textContent='Copied';}catch{copy.textContent='Select code to copy';}});
        toolbar.append(label,copy);
        const pre=element('pre'), code=element('code');
        // Lexical highlighting (not a compiler or full language grammar).
        const pattern=/(\/\/[^\n]*|#[^\n]*|"(?:[^"\\]|\\.)*"|'(?:[^'\\]|\\.)*'|\b(?:public|private|class|static|void|new|return|var|int|string|bool|async|await|if|else|for|foreach|while|using|import|def|function|const|let|SELECT|FROM|WHERE|JOIN|INSERT|UPDATE|DELETE|TRUE|FALSE|null|true|false)\b|\b\d+(?:\.\d+)?\b)/g;
        for(const part of codeText.split(pattern)){
            const cls=/^(\/\/|#)/.test(part)?'ai-token-comment':/^["']/.test(part)?'ai-token-string':/^\d/.test(part)?'ai-token-number':/^(public|private|class|static|void|new|return|var|int|string|bool|async|await|if|else|for|foreach|while|using|import|def|function|const|let|SELECT|FROM|WHERE|JOIN|INSERT|UPDATE|DELETE|TRUE|FALSE|null|true|false)$/.test(part)?'ai-token-keyword':'';
            code.append(cls?element('span',cls,part):document.createTextNode(part));
        }
        pre.append(code);wrapper.append(toolbar,pre);return wrapper;
    }
    const cells = line => line.trim().replace(/^\||\|$/g,'').split('|').map(v=>v.trim());
    function markdown(node, text) {
        raw.set(node,text);node.replaceChildren();node.classList.add('ai-markdown');
        const lines=text.replace(/\r\n/g,'\n').split('\n');
        for(let i=0;i<lines.length;){
            const line=lines[i];
            if(!line.trim()){i++;continue;}
            if(/^\s*```/.test(line)){
                const language=line.trim().slice(3).slice(0,40), body=[];i++;
                while(i<lines.length&&!/^\s*```/.test(lines[i]))body.push(lines[i++]);
                if(i<lines.length)i++;
                node.append(codeBlock(language,body));continue;
            }
            const heading=line.match(/^\s*(#{1,6})\s+(.+)$/);
            if(heading){const h=element('h'+Math.min(6,heading[1].length+2));inline(h,heading[2]);node.append(h);i++;continue;}
            if(line.includes('|') && i+1<lines.length && /^\s*\|?\s*:?-{3,}:?\s*(?:\|\s*:?-{3,}:?\s*)+\|?\s*$/.test(lines[i+1])){
                const wrap=element('div','ai-table-wrap'),table=element('table'),head=element('thead'),tr=element('tr');
                for(const value of cells(line)){const th=element('th');th.scope='col';inline(th,value);tr.append(th);}
                head.append(tr);table.append(head);const tbody=element('tbody');i+=2;
                while(i<lines.length&&lines[i].trim()&&lines[i].includes('|')&&!/^\s*```/.test(lines[i])){
                    const row=element('tr');for(const value of cells(lines[i++])){const td=element('td');inline(td,value);row.append(td);}tbody.append(row);
                }
                table.append(tbody);wrap.append(table);node.append(wrap);continue;
            }
            const item=line.match(/^\s*(-|\*|\d+\.)\s+(.+)/);
            if(item){
                const ordered=/\d/.test(item[1]),ul=element(ordered?'ol':'ul'),pattern=ordered?/^\s*\d+\.\s+(.+)/:/^\s*[-*]\s+(.+)/;
                while(i<lines.length){const m=lines[i].match(pattern);if(!m)break;const li=element('li');inline(li,m[1]);ul.append(li);i++;}node.append(ul);continue;
            }
            const p=element('p');inline(p,line);node.append(p);i++;
        }
    }
    document.querySelectorAll('[data-ai-answer]').forEach(node=>markdown(node,node.textContent));
    document.querySelectorAll('[data-ai-copy]').forEach(button=>button.addEventListener('click',async()=>{
        const answer=button.closest('.ai-answer').querySelector('[data-ai-answer]');
        try{await navigator.clipboard.writeText(raw.get(answer)??answer.textContent);button.textContent='Copied';}
        catch{button.textContent='Select answer to copy';}
    }));
    function showError(message){error.textContent=message;error.hidden=!message;}
    function refresh(){
        document.querySelectorAll('[data-ai-field]').forEach(el=>el.hidden=!el.dataset.aiField.split(' ').includes(scope.value));
        $('aiCharCount').textContent=question.value.length+' / 3000';
        const opt=provider.selectedOptions[0];
        $('aiExternalConsent').classList.toggle('ai-external-active',opt?.dataset.external==='true'||scope.value==='compound');
    }
    for(const el of [scope,provider])el.addEventListener('change',refresh);
    question.addEventListener('input',refresh);
    document.querySelectorAll('[data-ai-prompt]').forEach(button=>button.addEventListener('click',()=>{
        question.value=button.dataset.aiPrompt;scope.value=button.dataset.aiScope;mode.value=button.dataset.aiMode;refresh();question.focus();
    }));
    function updateFiles(){
        list.replaceChildren();
        status.textContent=selected.length+' of 4 files · '+(selected.reduce((n,f)=>n+f.size,0)/1048576).toFixed(2)+' MB';
        for(const [index,file] of selected.entries()){
            const row=element('li','ai-file-chip');
            const info=element('div');info.append(element('strong','',file.name),element('small','',Math.ceil(file.size/1024)+' KB'));
            const remove=element('button','ai-file-remove','×');remove.type='button';remove.setAttribute('aria-label','Remove '+file.name);
            remove.addEventListener('click',()=>{selected.splice(index,1);sync();updateFiles();});row.append(info,remove);list.append(row);
        }
    }
    function sync(){
        if(typeof DataTransfer!=='undefined'){const dt=new DataTransfer();selected.forEach(f=>dt.items.add(f));upload.files=dt.files;}
    }
    function addFiles(files){
        showError('');
        const next=[...selected];
        for(const f of files){
            if(next.some(x=>x.name===f.name&&x.size===f.size&&x.lastModified===f.lastModified))continue;
            if(f.size<=0||f.size>4194304||!/\.(pdf|docx|pptx|txt|csv|png|jpe?g)$/i.test(f.name)){showError('Invalid file: '+f.name+'. Choose a supported file under 4 MB.');continue;}
            if(next.length===4||next.reduce((n,x)=>n+x.size,f.size)>12582912){showError('Choose up to four files, 12 MB combined.');break;}
            next.push(f);
        }
        selected=next;sync();updateFiles();
    }
    upload.addEventListener('change',()=>addFiles(Array.from(upload.files)));
    const zone=$('aiUploadArea');
    for(const e of ['dragenter','dragover'])zone.addEventListener(e,event=>{event.preventDefault();zone.classList.add('ai-drag');});
    for(const e of ['dragleave','drop'])zone.addEventListener(e,event=>{event.preventDefault();zone.classList.remove('ai-drag');});
    zone.addEventListener('drop',event=>addFiles(Array.from(event.dataTransfer.files)));
    function scroll(){messages.scrollTop=messages.scrollHeight;}
    stop.addEventListener('click',()=>current?.abort());
    form.addEventListener('submit',async event=>{
        if(!window.fetch||!window.ReadableStream||!window.TextDecoder)return;
        event.preventDefault();if(current)return;
        const opt=provider.selectedOptions[0];
        if((opt?.dataset.external==='true'||scope.value==='compound')&&!form.querySelector('[name="Form.ExternalConsent"]:checked')){showError('Confirm external transmission before sending.');return;}
        if(!form.reportValidity())return;
        showError('');current=new AbortController();
        const data=new FormData(form);data.delete('uploads');for(const f of selected)data.append('uploads',f,f.name);
        const controls=[...form.querySelectorAll('input,select,textarea,button')].filter(el=>el!==stop&&!el.disabled);
        controls.forEach(el=>el.disabled=true);stop.hidden=false;send.hidden=true;form.setAttribute('aria-busy','true');
        const welcome=messages.querySelector('.ai-welcome');if(welcome)welcome.hidden=true;
        const user=element('article','ai-user-message');const bubble=element('div');bubble.append(element('span','ai-message-label','YOU'),element('p','',question.value));user.append(bubble);
        const card=element('article','ai-answer ai-live-answer'),body=element('div','ai-answer-body'),meta=element('div','ai-answer-meta');
        meta.append(element('strong','','LabSphere AI'),element('span','','Generating · unsaved'));
        const answer=element('div','ai-answer-text'),live=element('div','ai-live-status','Preparing evidence…');
        body.append(meta,live,answer);card.append(element('div','ai-avatar','✦'),body);messages.append(user,card);scroll();
        let content='', completed=false;
        try{
            const response=await fetch(form.action,{method:'POST',body:data,headers:{Accept:'application/x-ndjson'},signal:current.signal,credentials:'same-origin'});
            if(!response.ok){
                let msg=response.status===429?'Too many requests. Wait a minute before retrying.':response.status===413?'The request exceeds the upload limit.':'Request failed. Check your session and try again.';
                if(response.headers.get('content-type')?.includes('application/json')){const j=await response.json();msg=j.message||msg;}
                throw new Error(msg);
            }
            if(!response.headers.get('content-type')?.includes('application/x-ndjson')||!response.body)throw new Error('Session expired or streaming is unavailable. Reload the page.');
            const reader=response.body.getReader(), decoder=new TextDecoder();let buffer='';
            function handle(line){
                if(!line.trim())return;
                const msg=JSON.parse(line);
                if(msg.type==='progress'){progress.textContent=msg.value;live.textContent=msg.value;}
                else if(msg.type==='delta'){content+=msg.value;answer.textContent=content;scroll();}
                else if(msg.type==='error')throw new Error(msg.value);
                else if(msg.type==='complete'){
                    const target=new URL(msg.value,location.href);if(target.origin!==location.origin)throw new Error('Invalid response URL.');
                    completed=true;markdown(answer,content);live.textContent='Saved · opening conversation…';location.assign(target.href);
                }
            }
            while(!completed){const {value,done}=await reader.read();if(done)break;buffer+=decoder.decode(value,{stream:true});let nl;while((nl=buffer.indexOf('\n'))>=0){handle(buffer.slice(0,nl));buffer=buffer.slice(nl+1);}}
            buffer+=decoder.decode();if(!completed&&buffer.trim())handle(buffer);
            if(!completed)throw new Error('Connection ended before the answer was saved. Refresh conversation history before retrying.');
        }catch(e){
            const message=e.name==='AbortError'?'Generation stopped. Refresh history before retrying if saving had already started.':e.message;
            meta.lastChild.textContent='Incomplete · not confirmed saved';live.textContent=message;markdown(answer,content);showError(message);
            if(welcome&&!content){user.remove();card.remove();welcome.hidden=false;}
        }finally{
            current=null;controls.forEach(el=>el.disabled=false);stop.hidden=true;send.hidden=false;form.removeAttribute('aria-busy');progress.textContent='';
        }
    });
    refresh();updateFiles();if(messages.querySelector('.ai-answer'))scroll();
})();
