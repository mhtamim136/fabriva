import { ChevronLeft, ChevronRight } from 'lucide-react';
import { Button } from './ui';

export function PaginationBar({
  page,
  totalPages,
  totalCount,
  pageSize,
  loading = false,
  onPageChange,
}: {
  page: number;
  totalPages: number;
  totalCount: number;
  pageSize: number;
  loading?: boolean;
  onPageChange: (nextPage: number) => void;
}) {
  if (loading) {
    return (
      <div className="border-t border-slate-200 px-4 py-3 text-xs text-slate-400">
        Loading records...
      </div>
    );
  }
  if (totalCount === 0) return null;
  const start = (page - 1) * pageSize + 1;
  const end = Math.min(page * pageSize, totalCount);

  return (
    <div className="flex flex-wrap items-center justify-between gap-3 border-t border-slate-200 px-4 py-3 text-xs text-slate-500">
      <span className="tabular-nums">
        Showing <strong className="text-slate-800">{start}</strong>–<strong className="text-slate-800">{end}</strong> of{' '}
        <strong className="text-slate-800">{totalCount}</strong>
      </span>
      <div className="flex items-center gap-2">
        <Button
          size="sm"
          variant="outline"
          disabled={page <= 1}
          onClick={() => onPageChange(page - 1)}
        >
          <ChevronLeft className="h-3.5 w-3.5" />
          Prev
        </Button>
        <span className="font-mono text-xs text-slate-700 px-1.5">
          Page {page} / {Math.max(totalPages, 1)}
        </span>
        <Button
          size="sm"
          variant="outline"
          disabled={page >= totalPages}
          onClick={() => onPageChange(page + 1)}
        >
          Next
          <ChevronRight className="h-3.5 w-3.5" />
        </Button>
      </div>
    </div>
  );
}
