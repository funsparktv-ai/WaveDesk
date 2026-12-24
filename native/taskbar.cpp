// The small piece that makes the Windows 11 taskbar clear. WaveDesk asks Windows to load it into Explorer through XAML Diagnostics,
// the same public door that Visual Studio uses to look at an app's layout. All it ever does is change how solid two rectangles are:
// the taskbar's background and the thin line above it. If WaveDesk isn't running any more, it makes them solid again by itself.
#include <windows.h>
#include <ocidl.h>
#include <inspectable.h>
#include <xamlom.h>

static const CLSID TAP = { 0x5b1f6a0e, 0x3c74, 0x4e0b, { 0x9d, 0x52, 0x7a, 0x1e, 0x66, 0x0f, 0xd2, 0x42 } };
static const IID UI_ELEMENT = { 0x676d0be9, 0xb65c, 0x41c6, { 0xba, 0x40, 0x58, 0xcf, 0x87, 0xf2, 0x01, 0xc1 } };      // Windows.UI.Xaml.IUIElement
static const UINT LEVEL = WM_APP + 1;      // wParam: how solid, 0 to 100
static HMODULE self; static double solid = 1;

struct Piece { InstanceHandle handle; IUnknown* element; DWORD thread; };
static Piece pieces[32]; static InstanceHandle inside[96]; static int next = 0; static SRWLOCK lock = SRWLOCK_INIT;

#ifdef TRACE
static void Say(const wchar_t* a, const wchar_t* b) { wchar_t p[MAX_PATH], l[600]; GetTempPathW(MAX_PATH, p); lstrcatW(p, L"wavedesk-taskbar.log"); HANDLE f = CreateFileW(p, FILE_APPEND_DATA, FILE_SHARE_READ, 0, OPEN_ALWAYS, 0, 0); if (f == INVALID_HANDLE_VALUE) return; int n = wsprintfW(l, L"%s | %.200s | thread %u\r\n", a, b ? b : L"", GetCurrentThreadId()); DWORD w; WriteFile(f, l, n * 2, &w, 0); CloseHandle(f); }
#else
#define Say(a, b)
#endif

static void Put(IUnknown* e, double v) { typedef HRESULT(STDMETHODCALLTYPE* F)(void*, double); void** t = *(void***)e; ((F)t[10])(e, v); }      // put_Opacity
static void Apply() { DWORD me = GetCurrentThreadId(); for (Piece& p : pieces) if (p.element && p.thread == me) Put(p.element, solid); }      // only from the thread that owns the elements

static LRESULT CALLBACK Proc(HWND h, UINT m, WPARAM w, LPARAM l) {
    if (m == LEVEL) { solid = (w > 100 ? 100 : w) / 100.0; Apply(); return 1; }
    if (m == WM_TIMER) { if (solid < 1 && !FindWindowW(nullptr, L"WaveDesk hotkey")) { solid = 1; Apply(); } return 0; }
    return DefWindowProcW(h, m, w, l);
}
static void Listen() {      // one hidden window on the taskbar's own thread
    static bool made = false; if (made) return; made = true; WNDCLASSW c = {}; c.lpfnWndProc = Proc; c.hInstance = self; c.lpszClassName = L"WaveDeskClearTaskbar"; RegisterClassW(&c);
    HWND h = CreateWindowExW(0, c.lpszClassName, L"", 0, 0, 0, 0, 0, HWND_MESSAGE, nullptr, self, nullptr); if (h) SetTimer(h, 1, 4000, nullptr); Say(L"listening", h ? L"yes" : L"no");
}
static bool Same(BSTR a, const wchar_t* b) { return a && lstrcmpW(a, b) == 0; }
static bool Inside(InstanceHandle h) { for (InstanceHandle i : inside) if (i && i == h) return true; return false; }

class Watcher : public IObjectWithSite, public IVisualTreeServiceCallback2 {
    LONG refs = 1; IVisualTreeService* tree = nullptr; IXamlDiagnostics* diag = nullptr;
    static DWORD WINAPI Advise(void* p) { Watcher* w = (Watcher*)p; HRESULT r = w->tree->AdviseVisualTreeChange(static_cast<IVisualTreeServiceCallback*>(static_cast<IVisualTreeServiceCallback2*>(w))); Say(L"watching", SUCCEEDED(r) ? L"ok" : L"failed"); w->Release(); return 0; }
public:
    HRESULT STDMETHODCALLTYPE QueryInterface(REFIID i, void** o) override {
        if (!o) return E_POINTER; *o = nullptr;
        if (i == __uuidof(IUnknown) || i == __uuidof(IObjectWithSite)) *o = static_cast<IObjectWithSite*>(this); else if (i == __uuidof(IVisualTreeServiceCallback) || i == __uuidof(IVisualTreeServiceCallback2)) *o = static_cast<IVisualTreeServiceCallback2*>(this); else return E_NOINTERFACE;
        AddRef(); return S_OK;
    }
    ULONG STDMETHODCALLTYPE AddRef() override { return InterlockedIncrement(&refs); }
    ULONG STDMETHODCALLTYPE Release() override { LONG n = InterlockedDecrement(&refs); if (n == 0) delete this; return n; }
    HRESULT STDMETHODCALLTYPE GetSite(REFIID, void** o) override { if (o) *o = nullptr; return E_FAIL; }
    HRESULT STDMETHODCALLTYPE SetSite(IUnknown* s) override {
        if (!s || tree) return S_OK; if (FAILED(s->QueryInterface(__uuidof(IVisualTreeService), (void**)&tree)) || FAILED(s->QueryInterface(__uuidof(IXamlDiagnostics), (void**)&diag))) return E_FAIL;
        AddRef(); HANDLE t = CreateThread(nullptr, 0, Advise, this, 0, nullptr); if (t) CloseHandle(t); else Release(); return S_OK;      // on its own thread, or Explorer would wait for itself
    }
    HRESULT STDMETHODCALLTYPE OnElementStateChanged(InstanceHandle, VisualElementState, LPCWSTR) override { return S_OK; }
    HRESULT STDMETHODCALLTYPE OnVisualTreeChange(ParentChildRelation r, VisualElement e, VisualMutationType what) override {
        AcquireSRWLockExclusive(&lock); IUnknown* gone = nullptr;
        if (what == Remove) { for (Piece& p : pieces) if (p.handle == e.Handle && p.element) { gone = p.element; p = {}; } for (InstanceHandle& i : inside) if (i == e.Handle) i = 0; }
        else if ((Same(e.Type, L"Taskbar.TaskbarBackground") && Same(e.Name, L"BackgroundControl")) || Inside(r.Parent)) {      // not the pop-ups above the taskbar
            Say(e.Type, e.Name); inside[next++ % 96] = e.Handle;
            if (Same(e.Name, L"BackgroundFill") || Same(e.Name, L"BackgroundStroke")) { IInspectable* o = nullptr; IUnknown* u = nullptr;
                if (SUCCEEDED(diag->GetIInspectableFromHandle(e.Handle, &o)) && o) { if (SUCCEEDED(o->QueryInterface(UI_ELEMENT, (void**)&u))) for (Piece& p : pieces) if (!p.element) { p = { e.Handle, u, GetCurrentThreadId() }; u = nullptr; Listen(); Put(p.element, solid); break; } if (u) u->Release(); o->Release(); } }
        }
        ReleaseSRWLockExclusive(&lock); if (gone) gone->Release(); return S_OK;
    }
};

class Factory : public IClassFactory {
public:
    HRESULT STDMETHODCALLTYPE QueryInterface(REFIID i, void** o) override { if (!o) return E_POINTER; if (i == __uuidof(IUnknown) || i == __uuidof(IClassFactory)) { *o = this; return S_OK; } *o = nullptr; return E_NOINTERFACE; }
    ULONG STDMETHODCALLTYPE AddRef() override { return 2; } ULONG STDMETHODCALLTYPE Release() override { return 1; } HRESULT STDMETHODCALLTYPE LockServer(BOOL) override { return S_OK; }
    HRESULT STDMETHODCALLTYPE CreateInstance(IUnknown* a, REFIID i, void** o) override { if (a) return CLASS_E_NOAGGREGATION; Watcher* w = new Watcher(); HRESULT r = w->QueryInterface(i, o); w->Release(); return r; }
};
static Factory factory;

extern "C" HRESULT WINAPI GetClass(REFCLSID c, REFIID i, void** o) { return c == TAP ? factory.QueryInterface(i, o) : CLASS_E_CLASSNOTAVAILABLE; }
extern "C" HRESULT WINAPI CanUnload() { return S_FALSE; }      // stays until Explorer restarts
BOOL WINAPI DllMain(HINSTANCE h, DWORD why, void*) { if (why == DLL_PROCESS_ATTACH) { self = h; DisableThreadLibraryCalls(h); } return TRUE; }
