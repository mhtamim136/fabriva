import { createContext, useCallback, useContext, useState, type ReactNode } from 'react';
import { AlertCircle, CheckCircle2, Info, X } from 'lucide-react';
import { cn } from '../lib/utils';

type ToastKind = 'success' | 'error' | 'info';

interface ToastItem {
  id: number;
  kind: ToastKind;
  text: string;
}

const ToastContext = createContext<{ notify: (text: string, kind?: ToastKind) => void }>({
  notify: () => {},
});

export function ToastProvider({ children }: { children: ReactNode }) {
  const [items, setItems] = useState<ToastItem[]>([]);

  const notify = useCallback((text: string, kind: ToastKind = 'info') => {
    const id = Date.now() + Math.random();
    setItems((prev) => [...prev, { id, kind, text }]);
    setTimeout(() => {
      setItems((prev) => prev.filter((t) => t.id !== id));
    }, 4500);
  }, []);

  const dismiss = (id: number) => setItems((prev) => prev.filter((t) => t.id !== id));

  return (
    <ToastContext.Provider value={{ notify }}>
      {children}
      <div className="fixed bottom-4 right-4 z-[200] flex flex-col gap-2 max-w-sm pointer-events-auto">
        {items.map((item) => (
          <div
            key={item.id}
            className={cn(
              'flex items-start gap-2.5 rounded-lg border px-3.5 py-2.5 text-sm shadow-md bg-white',
              item.kind === 'success' && 'border-emerald-200 text-emerald-900',
              item.kind === 'error' && 'border-red-200 text-red-900',
              item.kind === 'info' && 'border-blue-200 text-slate-800',
            )}
          >
            {item.kind === 'success' && <CheckCircle2 className="h-4 w-4 text-emerald-600 mt-0.5 shrink-0" />}
            {item.kind === 'error' && <AlertCircle className="h-4 w-4 text-red-600 mt-0.5 shrink-0" />}
            {item.kind === 'info' && <Info className="h-4 w-4 text-[#2563EB] mt-0.5 shrink-0" />}
            <span className="flex-1">{item.text}</span>
            <button
              type="button"
              onClick={() => dismiss(item.id)}
              className="text-slate-400 hover:text-slate-600 cursor-pointer"
            >
              <X className="h-3.5 w-3.5" />
            </button>
          </div>
        ))}
      </div>
    </ToastContext.Provider>
  );
}

export function useToast() {
  return useContext(ToastContext);
}
