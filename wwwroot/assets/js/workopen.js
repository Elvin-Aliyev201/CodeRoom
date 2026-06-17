
const rtProjectId = window.workspaceConfig.projectId.toString();
let rtCurrentFileId = window.workspaceConfig.initialFileId.toString();
const rtUserName = window.workspaceConfig.userName;
const isReadOnly = window.workspaceConfig.isReadOnly;

let monacoEditor = null;
let openTabs = [];
let activeTabId = null;

let isSaving = false;
let autoSaveTimer = null;
let autoRunTimer = null;
let isProgrammaticChange = false;
let isRemoteUpdate = false;
let currentFileVersion = Date.now();
let debounceTimer;
let typingTimer;
const typingInterval = 1500;
let isTyping = false;
let lastCursorSendTime = 0;
let cursorDecorations = null;
let remoteCursorsMap = {};
let lastMyTypingTime = 0;

let oldestMessageDate = null;
let isFetchingHistory = false;
let hasMoreHistory = true;


const cursorStyle = document.createElement('style');
cursorStyle.innerHTML = `
    .remote-cursor-marker {
        border-left: 2px solid #58a6ff !important;
        box-shadow: 0 0 4px #58a6ff !important;
        position: absolute !important;
        height: 100% !important;
        z-index: 99 !important;
    }
`;
document.head.appendChild(cursorStyle);


const connection = new signalR.HubConnectionBuilder()
    .withUrl("/hubs/workspace")
    .withAutomaticReconnect([0, 2000, 5000, 10000, 30000])
    .build();

connection.onreconnected((connectionId) => {
    console.log("Bağlantı bərpa olundu! Otağa yenidən daxil oluruq...");
    connection.invoke("JoinProject", rtProjectId, rtUserName).catch(err => console.error(err));
});

connection.on("OnlineUsersUpdated", function (userList) {
    const container = document.getElementById("online-users-list");
    if (!container) return;
    container.innerHTML = "";
    userList.forEach(user => {
        container.innerHTML += `
            <div style="display: flex; align-items: center; gap: 8px; padding: 5px 0; font-size: 13.5px; color: #c9d1d9;">
                <span style="display: inline-block; width: 8px; height: 8px; background-color: #3fb950; border-radius: 50%; box-shadow: 0 0 6px #3fb950; flex-shrink: 0;"></span>
                <span>${user}</span>
            </div>`;
    });
});

connection.on("ReceiveCursor", function (connectionId, fileId, lineNumber, column) {
    if (!monacoEditor || fileId.toString() !== rtCurrentFileId.toString() || !cursorDecorations) return;
    remoteCursorsMap[connectionId] = {
        range: new monaco.Range(lineNumber, column, lineNumber, column),
        options: { className: 'remote-cursor-marker' }
    };
    cursorDecorations.set(Object.values(remoteCursorsMap));
});

connection.on("ReceiveCodeChange", function (fileId, newContent, newVersion) {
    if (!monacoEditor || fileId.toString() !== rtCurrentFileId.toString()) return;

    const now = Date.now();
    if (now - lastMyTypingTime < 800) return; 

    currentFileVersion = newVersion;
    isRemoteUpdate = true;
    try {
        const fullRange = monacoEditor.getModel().getFullModelRange();
        monacoEditor.executeEdits("signalr-update", [{ range: fullRange, text: newContent, forceMoveMarkers: true }]);
    } catch (error) { console.error("Monaco Editor Xətası:", error); }
    finally { isRemoteUpdate = false; }
});

connection.on("UserTyping", function (fileId, incomingUserName) {
    if (fileId.toString() !== rtCurrentFileId.toString()) return;
    const indicator = document.getElementById("typing-indicator");
    if (indicator) { indicator.innerText = `${incomingUserName} yazır... ✍️`; indicator.style.display = "block"; }
});

connection.on("UserStoppedTyping", function (fileId, incomingUserName) {
    if (fileId.toString() !== rtCurrentFileId.toString()) return;
    const indicator = document.getElementById("typing-indicator");
    if (indicator) { indicator.style.display = "none"; indicator.innerText = ""; }
});

connection.on("ChatMessageReceived", function (messageVm) { appendMessageToUI(messageVm); });
connection.on("ChatError", function (errorMsg) { alert("⚠️ Sistem Xətası: " + errorMsg); });
connection.on("WorkspaceReverted", function () {
    alert("⚠️ Workspace əvvəlki snapshot-a qaytarıldı. Səhifə yenilənir...");
    window.location.reload();
});

async function startWorkspaceConnection() {
    try {
        await connection.start();
        console.log("✅ Connected to workspace hub");
        await connection.invoke("JoinProject", rtProjectId, rtUserName);
    } catch (err) {
        console.error("❌ SignalR Connection Error: ", err);
        setTimeout(startWorkspaceConnection, 5000);
    }
}


require.config({ paths: { 'vs': 'https://cdnjs.cloudflare.com/ajax/libs/monaco-editor/0.45.0/min/vs' } });
require(['vs/editor/editor.main'], function () {
    monacoEditor = monaco.editor.create(document.getElementById('editorContainer'), {
        value: "",
        language: "plaintext",
        theme: "vs-dark",
        automaticLayout: true,
        fontSize: 14,
        minimap: { enabled: false },
        readOnly: isReadOnly,
        scrollBeyondLastLine: false,
        fontFamily: "'JetBrains Mono', Consolas, 'Courier New', monospace"
    });
    window.editor = monacoEditor;

    const waitForEditor = setInterval(function () {
        if (monacoEditor) {
            clearInterval(waitForEditor);
            cursorDecorations = monacoEditor.createDecorationsCollection();

            monacoEditor.onDidChangeModelContent(function (e) {
                if (isRemoteUpdate || isProgrammaticChange) return;

                lastMyTypingTime = Date.now();

                if (!isTyping) {
                    isTyping = true;
                    connection.invoke("TypingStarted", rtProjectId, rtCurrentFileId, rtUserName).catch(err => console.error(err));
                }
                clearTimeout(typingTimer);
                typingTimer = setTimeout(function () {
                    isTyping = false;
                    connection.invoke("TypingStopped", rtProjectId, rtCurrentFileId, rtUserName).catch(err => console.log(err));
                }, typingInterval);

                clearTimeout(debounceTimer);
                debounceTimer = setTimeout(function () {
                    currentFileVersion = Date.now();
                    const content = monacoEditor.getValue();
                    connection.invoke("FileChanged", rtProjectId, rtCurrentFileId, content, currentFileVersion).catch(err => console.log(err));
                }, 400);

                if (!isReadOnly) {
                    const statusEl = document.getElementById('saveStatus');
                    if (statusEl) statusEl.innerHTML = '<span class="spinner-border spinner-border-sm text-primary" style="width: 1rem; height: 1rem;"></span> Yazılır...';
                    clearTimeout(autoSaveTimer);
                    autoSaveTimer = setTimeout(() => { saveCurrentFile(); }, 1500);
                }

                const autoRunToggle = document.getElementById('autoRunToggle');
                if (autoRunToggle && autoRunToggle.checked) {
                    clearTimeout(autoRunTimer);
                    autoRunTimer = setTimeout(() => { compileAndRun(); }, 400);
                }
            });

            monacoEditor.onDidChangeCursorPosition(function (e) {
                const now = Date.now();
                if (now - lastCursorSendTime > 100) {
                    lastCursorSendTime = now;
                    connection.invoke("SendCursor", rtProjectId, rtCurrentFileId, e.position.lineNumber, e.position.column).catch(err => console.error(err));
                }
            });

            monacoEditor.addCommand(monaco.KeyMod.CtrlCmd | monaco.KeyCode.KeyS, function () {
                if (!isReadOnly) manualSave();
            });

            const initialFileId = window.workspaceConfig.initialFileId;
            if (initialFileId > 0) {
                const initialContent = document.getElementById('hiddenInitialContent').value;
                openTabs.push({ id: initialFileId, name: window.workspaceConfig.initialFileName, content: initialContent });
                setActiveTab(initialFileId);
                setTimeout(() => compileAndRun(), 500);
            } else {
                updateEditorUI();
            }
        }
    }, 200);
});


window.openFile = async function (fileId, fileName) {
    if (openTabs.find(t => t.id === fileId)) { setActiveTab(fileId); return; }
    try {
        const response = await fetch(`/workspace/${rtProjectId}/file/${fileId}`);
        if (!response.ok) return alert(`Faylı açmaq mümkün olmadı.`);
        const fileData = await response.json();
        openTabs.push({ id: fileData.id, name: fileData.name, content: fileData.content });
        setActiveTab(fileId);
        compileAndRun();
    } catch (err) { alert("Sistem xətası baş verdi."); }
}

function setActiveTab(fileId) {
    if (activeTabId && monacoEditor) {
        const oldTab = openTabs.find(t => t.id === activeTabId);
        if (oldTab) oldTab.content = monacoEditor.getValue();
    }
    activeTabId = fileId;
    rtCurrentFileId = fileId ? fileId.toString() : "";
    renderTabs();
    updateEditorUI();
    highlightSidebarItem();
}

function updateEditorUI() {
    const welcomeEl = document.getElementById('welcomeScreen');
    const workspaceContainer = document.getElementById('workspaceContainer');
    const toolbar = document.getElementById('editorToolbar');

    if (!activeTabId) {
        if (welcomeEl) welcomeEl.classList.remove('d-none');
        if (workspaceContainer) workspaceContainer.classList.add('d-none');
        if (toolbar) toolbar.classList.add('d-none');
        return;
    }

    if (welcomeEl) welcomeEl.classList.add('d-none');
    if (workspaceContainer) workspaceContainer.classList.remove('d-none');
    if (toolbar) toolbar.classList.remove('d-none');

    if (monacoEditor) {
        setTimeout(() => { monacoEditor.layout(); }, 50);
        const activeTab = openTabs.find(t => t.id === activeTabId);
        if (activeTab) {
            isProgrammaticChange = true;
            monacoEditor.setValue(activeTab.content || "");
            const lang = getLanguageFromExtension(activeTab.name);
            monaco.editor.setModelLanguage(monacoEditor.getModel(), lang);
            isProgrammaticChange = false;
            const saveStatus = document.getElementById('saveStatus');
            if (saveStatus) saveStatus.innerHTML = '<i class="bi bi-cloud-check text-muted"></i> Saved';
        }
    }
}

function getLanguageFromExtension(fileName) {
    const ext = fileName.split('.').pop().toLowerCase();
    const map = { 'js': 'javascript', 'ts': 'typescript', 'html': 'html', 'css': 'css', 'cs': 'csharp', 'json': 'json', 'md': 'markdown', 'sql': 'sql', 'py': 'python' };
    return map[ext] || 'plaintext';
}

function renderTabs() {
    const container = document.getElementById('tabsContainer');
    if (!container) return;
    container.innerHTML = '';
    openTabs.forEach(tab => {
        const isActive = tab.id === activeTabId ? 'active' : '';
        container.innerHTML += `
            <div class="tab ${isActive}" onclick="setActiveTab(${tab.id})">
                ${tab.name}
                <i class="bi bi-x tab-close" onclick="closeTab(event, ${tab.id})"></i>
            </div>
        `;
    });
}

function highlightSidebarItem() {
    document.querySelectorAll('.file-item').forEach(el => el.classList.remove('active'));
    if (activeTabId) {
        const activeEl = document.getElementById('file-item-' + activeTabId);
        if (activeEl) activeEl.classList.add('active');
    }
}

window.closeTab = function (event, fileId) {
    if (event) event.stopPropagation();
    const tabIndex = openTabs.findIndex(t => t.id === fileId);
    if (tabIndex === -1) return;
    openTabs.splice(tabIndex, 1);

    if (activeTabId === fileId) {
        if (openTabs.length > 0) {
            const newIndex = tabIndex > 0 ? tabIndex - 1 : 0;
            setActiveTab(openTabs[newIndex].id);
        } else {
            setActiveTab(null);
        }
    } else { renderTabs(); }
    compileAndRun();
}


window.manualSave = function () { clearTimeout(autoSaveTimer); saveCurrentFile(); }

async function saveCurrentFile() {
    if (!activeTabId || isSaving || isReadOnly || !monacoEditor) return;
    isSaving = true;
    const contentToSave = monacoEditor.getValue();
    const statusEl = document.getElementById('saveStatus');
    if (statusEl) statusEl.innerHTML = '<span class="spinner-border spinner-border-sm text-primary" style="width: 1rem; height: 1rem;"></span> Saxlanılır...';

    try {
        const response = await fetch(`/workspace/${rtProjectId}/file/${activeTabId}/save`, {
            method: 'POST',
            headers: { 'Content-Type': 'application/json' },
            body: JSON.stringify({ content: contentToSave })
        });
        if (response.ok) {
            const data = await response.json();
            if (statusEl) statusEl.innerHTML = `<i class="bi bi-cloud-check text-success"></i> ${data.message} ${data.time}`;
            const tab = openTabs.find(t => t.id === activeTabId);
            if (tab) tab.content = contentToSave;
        } else {
            if (statusEl) statusEl.innerHTML = `<i class="bi bi-exclamation-triangle text-danger"></i> Xəta: ${response.status}`;
        }
    } catch (err) { if (statusEl) statusEl.innerHTML = '<i class="bi bi-exclamation-triangle text-danger"></i> Şəbəkə Xətası'; }
    finally { isSaving = false; }
}

window.manualRunPreview = function () { compileAndRun(); }


function compileAndRun() {
    if (activeTabId && monacoEditor && !isProgrammaticChange) {
        const activeTab = openTabs.find(t => t.id === activeTabId);
        if (activeTab) activeTab.content = monacoEditor.getValue();
    }

    let htmlCode = ""; let cssCode = ""; let jsCode = "";
    openTabs.forEach(tab => {
        const name = tab.name.toLowerCase();
        if (name.endsWith('.html')) htmlCode += (tab.content || "") + "\n";
        else if (name.endsWith('.css')) cssCode += (tab.content || "") + "\n";
        else if (name.endsWith('.js')) jsCode += (tab.content || "") + "\n";
    });

    
    const compiledDoc = `
        <!DOCTYPE html>
        <html lang="az">
        <head>
            <meta charset="utf-8">
            <style>${cssCode}</style>
            <script>
                // Otağın konsoluna məlumat göndərən Casus Kod
                const originalLog = console.log;
                const originalError = console.error;
                const originalWarn = console.warn;
                const originalInfo = console.info;

                function sendToParent(type, args) {
                    const msg = Array.from(args).map(a => typeof a === 'object' ? JSON.stringify(a) : String(a)).join(' ');
                    window.parent.postMessage({ type: 'console', logType: type, message: msg }, '*');
                }

                console.log = function(...args) { sendToParent('log', args); originalLog.apply(console, args); };
                console.error = function(...args) { sendToParent('error', args); originalError.apply(console, args); };
                console.warn = function(...args) { sendToParent('warn', args); originalWarn.apply(console, args); };
                console.info = function(...args) { sendToParent('info', args); originalInfo.apply(console, args); };
                
                window.onerror = function(message, source, lineno, colno, error) {
                    sendToParent('error', [message + ' (Sətir: ' + lineno + ')']);
                };
            <\/script>
        </head>
        <body>
            ${htmlCode}
            <script>
                try { ${jsCode} } catch (err) { console.error(err); }
            <\/script>
        </body>
        </html>
    `;

    const iframe = document.getElementById('previewFrame');
    if (iframe) {
        iframe.srcdoc = "";
        setTimeout(() => { iframe.srcdoc = compiledDoc; }, 10);
    }
}


window.toggleTerminal = function () {
    const term = document.getElementById('terminalPanel');
    term.classList.toggle('collapsed');
   
    setTimeout(() => { if (monacoEditor) monacoEditor.layout(); }, 300);
}

window.clearTerminal = function () {
    document.getElementById('terminalOutput').innerHTML = '';
}


window.addEventListener('message', function (e) {
    if (e.data && e.data.type === 'console') {
        const output = document.getElementById('terminalOutput');
        if (!output) return;

        const time = new Date().toLocaleTimeString('az-AZ', { hour: '2-digit', minute: '2-digit', second: '2-digit' });
        const msg = escapeHtml(e.data.message);
        const logType = e.data.logType; 

        output.insertAdjacentHTML('beforeend', `<div class="terminal-log ${logType}"><span class="terminal-time">[${time}]</span> ${msg}</div>`);
        output.scrollTop = output.scrollHeight; 
    }
});


window.addFileUI = function () {
    if (document.getElementById('new-file-container')) { document.getElementById('newFileInput').focus(); return; }
    const fileList = document.getElementById('fileList');
    fileList.insertAdjacentHTML('afterbegin', `<div class="file-item flex-column align-items-stretch" id="new-file-container"><div class="file-edit w-100 mt-1" onclick="event.stopPropagation();"><input type="text" class="form-control form-control-sm bg-dark text-light border-secondary rename-input" id="newFileInput" placeholder="Faylın adı..." spellcheck="false" /><small class="text-danger rename-error d-none" id="newFileError" style="font-size: 11px; margin-top: 4px; display: block;"></small></div></div>`);
    const inputContainer = document.getElementById('new-file-container'); const input = document.getElementById('newFileInput'); const errorText = document.getElementById('newFileError');
    input.focus();
    input.onkeydown = async (e) => { if (e.key === 'Escape') { inputContainer.remove(); } else if (e.key === 'Enter') { e.preventDefault(); await submitNewFile(input.value.trim(), inputContainer, input, errorText); } };
    input.onblur = () => { if (!input.disabled && input.value.trim() === '') inputContainer.remove(); };
}

async function submitNewFile(fileName, inputContainer, input, errorText) {
    if (!fileName) { inputContainer.remove(); return; }
    input.disabled = true; errorText.classList.add('d-none');
    try {
        const response = await fetch(`/workspace/${rtProjectId}/file/add`, { method: 'POST', headers: { 'Content-Type': 'application/json' }, body: JSON.stringify({ fileName: fileName }) });
        if (response.ok) {
            const data = await response.json(); inputContainer.remove();
            document.getElementById('fileList').insertAdjacentHTML('beforeend', `<div class="file-item flex-column align-items-stretch" id="file-item-${data.id}"><div class="file-display d-flex justify-content-between align-items-center w-100" onclick="openFile(${data.id}, '${data.name}')"><span class="d-flex align-items-center"><i class="bi bi-file-earmark-code me-2" style="color: var(--accent-blue);"></i><span class="file-name-text text-light">${data.name}</span></span><div class="file-actions" onclick="event.stopPropagation();"><i class="bi bi-pencil text-light" onclick="startInlineRename(${data.id}, '${data.name}')" title="Adını Dəyiş"></i><i class="bi bi-trash text-danger" onclick="deleteFile(${data.id}, '${data.name}')" title="Sil"></i></div></div><div class="file-edit d-none w-100 mt-1" onclick="event.stopPropagation();"><input type="text" class="form-control form-control-sm bg-dark text-light border-secondary rename-input" value="${data.name}" spellcheck="false" /><small class="text-danger rename-error d-none" style="font-size: 11px; margin-top: 4px; display: block;"></small></div></div>`);
        } else {
            let errorMsg = await response.text(); errorText.innerText = errorMsg || `Xəta: ${response.status}`; errorText.classList.remove('d-none'); input.disabled = false; input.focus();
        }
    } catch (err) { errorText.innerText = "Sistem xətası."; errorText.classList.remove('d-none'); input.disabled = false; input.focus(); }
}

window.deleteFile = async function (fileId, fileName) {
    if (!confirm(`'${fileName}' faylını silmək istədiyinizə əminsiniz?`)) return;
    try {
        const response = await fetch(`/workspace/${rtProjectId}/file/${fileId}/delete`, { method: 'POST' });
        if (response.ok) { document.getElementById('file-item-' + fileId).remove(); closeTab(null, fileId); }
        else { alert(await response.text() || "Silmə uğursuz oldu"); }
    } catch (err) { alert("Sistem xətası baş verdi."); }
}

window.startInlineRename = function (fileId, oldName) {
    const fileItem = document.getElementById(`file-item-${fileId}`); const displayDiv = fileItem.querySelector('.file-display'); const editDiv = fileItem.querySelector('.file-edit'); const input = editDiv.querySelector('.rename-input'); const errorText = editDiv.querySelector('.rename-error');
    displayDiv.classList.add('d-none'); editDiv.classList.remove('d-none'); input.value = oldName; errorText.classList.add('d-none'); input.disabled = false; input.focus(); input.select();
    input.onkeydown = async (e) => { if (e.key === 'Escape') cancelInlineRename(displayDiv, editDiv, input, oldName); else if (e.key === 'Enter') { e.preventDefault(); await submitInlineRename(fileId, oldName, input, displayDiv, editDiv, errorText); } };
    input.onblur = () => { if (!input.disabled) cancelInlineRename(displayDiv, editDiv, input, oldName); };
}

function cancelInlineRename(displayDiv, editDiv, input, oldName) { input.value = oldName; editDiv.classList.add('d-none'); displayDiv.classList.remove('d-none'); }

async function submitInlineRename(fileId, oldName, input, displayDiv, editDiv, errorText) {
    const newName = input.value.trim();
    if (!newName || newName === oldName) { cancelInlineRename(displayDiv, editDiv, input, oldName); return; }
    input.disabled = true; errorText.classList.add('d-none');
    try {
        const response = await fetch(`/workspace/${rtProjectId}/file/${fileId}/rename`, { method: 'POST', headers: { 'Content-Type': 'application/json' }, body: JSON.stringify({ newName: newName }) });
        if (response.ok) {
            displayDiv.querySelector('.file-name-text').innerText = newName;
            displayDiv.setAttribute('onclick', `openFile(${fileId}, '${newName}')`);
            displayDiv.querySelector('.bi-pencil').setAttribute('onclick', `startInlineRename(${fileId}, '${newName}')`);
            displayDiv.querySelector('.bi-trash').setAttribute('onclick', `deleteFile(${fileId}, '${newName}')`);
            const tab = openTabs.find(t => t.id === fileId); if (tab) { tab.name = newName; renderTabs(); }
            editDiv.classList.add('d-none'); displayDiv.classList.remove('d-none');
            compileAndRun();
        } else {
            errorText.innerText = await response.text() || `Xəta: ${response.status}`; errorText.classList.remove('d-none'); input.disabled = false; input.focus();
        }
    } catch (err) { errorText.innerText = "Sistem xətası."; errorText.classList.remove('d-none'); input.disabled = false; input.focus(); }
}

function escapeHtml(unsafe) { return (unsafe || "").replace(/&/g, "&amp;").replace(/</g, "&lt;").replace(/>/g, "&gt;").replace(/"/g, "&quot;").replace(/'/g, "&#039;"); }

function generateMessageHtml(msg) {
    const isSelf = msg.senderName === rtUserName;
    const timeString = new Date(msg.createdAtUtc).toLocaleTimeString('az-AZ', { hour: '2-digit', minute: '2-digit' });
    return `
        <div class="chat-msg ${isSelf ? 'self' : 'other'}">
            <div class="msg-sender">${isSelf ? 'Sən' : msg.senderName} <span class="msg-time">${timeString}</span></div>
            <div class="msg-bubble">${escapeHtml(msg.text)}</div>
        </div>`;
}

async function loadChatHistory(isLoadMore = false) {
    if (isFetchingHistory || !hasMoreHistory) return;
    isFetchingHistory = true;
    try {
        let url = `/Workspace/${rtProjectId}/chat/recent?take=50`;
        if (isLoadMore && oldestMessageDate) url += `&beforeDate=${oldestMessageDate}`;
        const response = await fetch(url);
        if (response.ok) {
            const messages = await response.json();
            const chatContainer = document.getElementById("chatMessages");
            if (messages.length === 0) { hasMoreHistory = false; return; }
            if (messages.length > 0) oldestMessageDate = messages[0].createdAtUtc;
            let htmlContent = messages.map(msg => generateMessageHtml(msg)).join('');
            if (isLoadMore) {
                const previousScrollHeight = chatContainer.scrollHeight;
                chatContainer.insertAdjacentHTML('afterbegin', htmlContent);
                chatContainer.scrollTop = chatContainer.scrollHeight - previousScrollHeight;
            } else {
                chatContainer.innerHTML = htmlContent;
                scrollToBottom();
            }
        }
    } catch (err) { console.error("Chat xətası", err); } finally { isFetchingHistory = false; }
}

function appendMessageToUI(msg, shouldScroll = true) {
    const chatContainer = document.getElementById("chatMessages");
    if (!chatContainer) return;
    chatContainer.insertAdjacentHTML('beforeend', generateMessageHtml(msg));
    if (shouldScroll) scrollToBottom();
}

function scrollToBottom() {
    const chatContainer = document.getElementById("chatMessages");
    if (chatContainer) requestAnimationFrame(() => { chatContainer.scrollTop = chatContainer.scrollHeight; });
}

window.sendChatMessage = function () {
    const input = document.getElementById("chatInput");
    const text = input.value.trim();
    if (!text) return;
    if (text.length > 2000) return alert("Mesaj 2000 simvoldan uzun ola bilməz!");
    connection.invoke("SendChatMessage", parseInt(rtProjectId), text).catch(err => alert("Şəbəkə xətası: " + err.toString()));
    input.value = ""; input.focus();
}

document.getElementById("chatInput")?.addEventListener("keypress", function (e) { if (e.key === "Enter") sendChatMessage(); });
document.getElementById("chatMessages")?.addEventListener("scroll", function () { if (this.scrollTop === 0) loadChatHistory(true); });


async function loadSnapshots() {
    try {
        const response = await fetch(`/Workspace/${rtProjectId}/snapshots`);
        if (response.ok) {
            const snapshots = await response.json();
            const listContainer = document.getElementById("snapshotList");
            listContainer.innerHTML = "";
            if (snapshots.length === 0) { listContainer.innerHTML = `<div style="color: var(--text-muted); font-size: 11px; padding: 5px;">Hələ snapshot yoxdur.</div>`; return; }
            snapshots.forEach(snap => {
                const timeString = new Date(snap.createdAtUtc).toLocaleString('az-AZ', { day: '2-digit', month: '2-digit', hour: '2-digit', minute: '2-digit' });
                listContainer.insertAdjacentHTML('beforeend', `
                    <div style="background-color: var(--bg-panel); padding: 8px; border-radius: 6px; border: 1px solid var(--border-color); font-size: 12px; margin-bottom: 5px;">
                        <div style="display: flex; justify-content: space-between; align-items: center; margin-bottom: 5px;">
                            <strong style="color: var(--accent-blue);">${escapeHtml(snap.name)}</strong>
                            <span style="font-size: 10px; opacity: 0.6;">${timeString}</span>
                        </div>
                        <div style="display: flex; justify-content: space-between; align-items: center;">
                            <span style="color: var(--text-muted); font-size: 10px;">👤 ${snap.createdByUserName}</span>
                            <button onclick="revertSnapshot(${snap.id})" style="background: none; border: 1px solid var(--accent-green); color: var(--accent-green); border-radius: 4px; padding: 2px 6px; font-size: 10px; cursor: pointer; transition: 0.2s;" onmouseover="this.style.background='var(--accent-green)'; this.style.color='#fff';" onmouseout="this.style.background='none'; this.style.color='var(--accent-green)';">Revert</button>
                        </div>
                    </div>
                `);
            });
        }
    } catch (err) { console.error("Snapshot xətası:", err); }
}

window.createSnapshot = function () {
    document.getElementById('snapshotModal').style.display = 'flex';
    const input = document.getElementById('snapshotNameInput');
    input.value = ''; input.focus();
}
window.closeSnapshotModal = function () { document.getElementById('snapshotModal').style.display = 'none'; }
window.confirmSnapshot = async function () {
    const snapName = document.getElementById('snapshotNameInput').value.trim();
    closeSnapshotModal();
    try {
        const response = await fetch(`/Workspace/${rtProjectId}/snapshots`, { method: 'POST', headers: { 'Content-Type': 'application/json' }, body: JSON.stringify(snapName) });
        const result = await response.json();
        if (result.success) loadSnapshots();
        else alert("Xəta: " + result.message);
    } catch (err) { alert("Şəbəkə xətası baş verdi."); }
}
window.revertSnapshot = async function (snapshotId) {
    if (!confirm("DİQQƏT! Bu əməliyyat mövcud faylları siləcək və o anki vəziyyətə qayıdacaq. Əminsiniz?")) return;
    try {
        const response = await fetch(`/Workspace/${rtProjectId}/snapshots/${snapshotId}/revert`, { method: 'POST' });
        const result = await response.json();
        if (result.success) { alert("✅ Uğurla bərpa edildi! Səhifə yenilənir..."); window.location.reload(); }
        else alert("Xəta: " + result.message);
    } catch (err) { alert("Şəbəkə xətası."); }
}

async function loadRooms() {
    try {
        const response = await fetch(`/Workspace/${rtProjectId}/Rooms`);
        if (response.ok) {
            const rooms = await response.json();
            const listContainer = document.getElementById("roomList");
            listContainer.innerHTML = "";
            if (rooms.length === 0) { listContainer.innerHTML = `<div style="color: var(--text-muted); font-size: 11px; padding: 5px;">Aktiv otaq yoxdur.</div>`; return; }
            rooms.forEach(room => {
                listContainer.insertAdjacentHTML('beforeend', `
                    <div style="background-color: var(--bg-panel); padding: 8px; border-radius: 6px; border: 1px solid var(--border-color); font-size: 12px; margin-bottom: 5px; display: flex; justify-content: space-between; align-items: center;">
                        <div><strong style="color: #fff;">${escapeHtml(room.name)}</strong><br/><span style="font-size: 9px; color: var(--text-muted);">👤 ${room.createdByUserName}</span></div>
                        <button onclick="joinRoom(${room.id})" style="background: var(--accent-green); color: #fff; border: none; border-radius: 4px; padding: 4px 10px; font-size: 11px; cursor: pointer; font-weight: bold;">Qoşul</button>
                    </div>
                `);
            });
        }
    } catch (err) { console.error("Otaqlar yüklənmədi:", err); }
}

window.createNewRoom = async function () {
    const roomName = prompt("Otağın adını daxil edin (məs: Debug Session):");
    if (!roomName) return;
    try {
        const response = await fetch(`/Workspace/${rtProjectId}/Rooms`, { method: 'POST', headers: { 'Content-Type': 'application/json' }, body: JSON.stringify(roomName) });
        const result = await response.json();
        if (result.success) loadRooms();
        else alert("Xəta: " + result.message);
    } catch (err) { alert("Şəbəkə xətası."); }
}

window.joinRoom = function (roomId) { window.open(`/Rooms/${roomId}`, '_blank', 'width=800,height=600'); }


const gutter = document.getElementById('gutter');
const editorEl = document.getElementById('editorContainer');
const previewEl = document.getElementById('previewContainer');
let isResizing = false;

if (gutter) {
    gutter.addEventListener('mousedown', function (e) {
        isResizing = true;
        document.body.style.cursor = 'col-resize';
        if (previewEl.querySelector('iframe')) previewEl.querySelector('iframe').style.pointerEvents = 'none';
    });

    document.addEventListener('mousemove', function (e) {
        if (!isResizing) return;
        let newWidth = (e.clientX / window.innerWidth) * 100;
        if (newWidth > 10 && newWidth < 90) {
            editorEl.style.width = newWidth + '%';
            previewEl.style.width = (100 - newWidth) + '%';
        }
        if (monacoEditor) monacoEditor.layout();
    });

    document.addEventListener('mouseup', function () {
        if (isResizing) {
            isResizing = false;
            document.body.style.cursor = 'default';
            if (previewEl.querySelector('iframe')) previewEl.querySelector('iframe').style.pointerEvents = 'auto';
        }
    });
}

window.addEventListener('resize', function () { if (monacoEditor) monacoEditor.layout(); });

document.addEventListener('DOMContentLoaded', () => {
    startWorkspaceConnection();
    loadChatHistory();
    loadSnapshots();
    loadRooms();
});




window.toggleLeftSidebar = function () {
    document.getElementById('sidebar').classList.toggle('collapsed');

    
    setTimeout(() => {
        if (monacoEditor) monacoEditor.layout();
    }, 300);
}

window.toggleChatSidebar = function () {
    document.getElementById('chatSidebar').classList.toggle('collapsed');

    
    setTimeout(() => {
        if (monacoEditor) monacoEditor.layout();
    }, 300);
}





window.formatCode = function () {
    if (!monacoEditor || window.workspaceConfig.isReadOnly) return;

   
    monacoEditor.getAction('editor.action.formatDocument').run().then(() => {
       
        const statusEl = document.getElementById('saveStatus');
        if (statusEl) {
            const originalHtml = statusEl.innerHTML;
            statusEl.innerHTML = '<i class="bi bi-magic text-success"></i> Formatlandı!';

           
            setTimeout(() => {
                statusEl.innerHTML = originalHtml;
            }, 2000);
        }

       
        compileAndRun();
    });
}


function downloadCode() {
   
    let codeContent = "";
    if (window.editor) {
        codeContent = window.editor.getValue();
    } else {
       
        console.error("Editor tapılmadı!");
        return;
    }
    let fileName = window.workspaceConfig.initialFileName || "code_room_export.cs";
    if (!fileName || fileName === "null") {
        fileName = "project_source.cs";
    }

  
    const blob = new Blob([codeContent], { type: "text/plain" });

    
    const link = document.createElement("a");
    link.href = URL.createObjectURL(blob);
    link.download = fileName;

  
    document.body.appendChild(link);
    link.click();

   
    document.body.removeChild(link);
    URL.revokeObjectURL(link.href);

  
    console.log(fileName + " uğurla endirildi.");
}