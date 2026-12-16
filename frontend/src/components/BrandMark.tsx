import { useId } from 'react';

export function BrandLogo({
  compact = false,
  tone = 'light',
  size = 'md',
  showFullName = false,
}: {
  compact?: boolean;
  tone?: 'light' | 'dark';
  size?: 'md' | 'lg' | 'hero';
  showFullName?: boolean;
}) {
  const gradId = useId();
  const isLight = tone === 'light';
  const dim = size === 'hero' ? 46 : size === 'lg' ? 40 : 34;

  const titleSize =
    size === 'hero' ? 'text-2xl' : size === 'lg' ? 'text-xl' : 'text-[17px]';

  return (
    <div className="flex items-center gap-3">
      <svg
        width={dim}
        height={dim}
        viewBox="0 0 36 36"
        fill="none"
        xmlns="http://www.w3.org/2000/svg"
        className="shrink-0 drop-shadow-sm"
      >
        <defs>
          <linearGradient id={gradId} x1="5" y1="5" x2="31" y2="31" gradientUnits="userSpaceOnUse">
            <stop stopColor="#2563EB" />
            <stop offset="1" stopColor="#0EA5E9" />
          </linearGradient>
        </defs>
        <rect width="36" height="36" rx="10" fill={isLight ? '#102C49' : '#0B2239'} />
        <rect
          x="0.75"
          y="0.75"
          width="34.5"
          height="34.5"
          rx="9.25"
          stroke={isLight ? 'rgba(96,165,250,0.35)' : 'rgba(37,99,235,0.22)'}
          strokeWidth="1.2"
        />
        <path
          d="M9.5 13.2L18 8.4L26.5 13.2V22.8L18 27.6L9.5 22.8V13.2Z"
          fill={`url(#${gradId})`}
        />
        <path
          d="M13.8 18.2L16.6 21L22.5 15"
          stroke="#FFFFFF"
          strokeWidth="2.4"
          strokeLinecap="round"
          strokeLinejoin="round"
        />
      </svg>

      {!compact && (
        <div className="min-w-0">
          <div className="flex items-center gap-2">
            <span
              className={`${titleSize} font-black tracking-[0.08em] uppercase leading-none ${
                isLight ? 'text-white' : 'text-[#0B2239]'
              }`}
            >
              FAB
              <span
                className={
                  isLight
                    ? 'bg-gradient-to-r from-sky-300 to-blue-400 bg-clip-text text-transparent'
                    : 'bg-gradient-to-r from-[#2563EB] to-[#0284C7] bg-clip-text text-transparent'
                }
              >
                RIVA
              </span>
            </span>
          </div>

          {showFullName ? (
            <div
              className={`mt-1.5 text-[11px] font-medium leading-snug max-w-xs ${
                isLight ? 'text-blue-100/90' : 'text-slate-600'
              }`}
            >
              Fabric &amp; Apparel Blockchain Records Integrity Verification Authority
            </div>
          ) : (
            <div
              className={`mt-1 text-[9.5px] font-semibold uppercase tracking-[0.14em] leading-none ${
                isLight ? 'text-sky-300/85' : 'text-[#2563EB]/90'
              }`}
            >
              Trade Integrity Authority
            </div>
          )}
        </div>
      )}
    </div>
  );
}

export function InitialsBadge({
  name,
  tone = 'blue',
  size = 'md',
}: {
  name: string;
  tone?: 'blue' | 'navy' | 'emerald';
  size?: 'md' | 'lg';
}) {
  const parts = name.trim().split(/\s+/).filter(Boolean);
  const initials =
    parts.length >= 2
      ? `${parts[0][0]}${parts[1][0]}`.toUpperCase()
      : (parts[0]?.slice(0, 2) ?? 'FB').toUpperCase();

  const colors = {
    blue: 'bg-blue-50 text-[#2563EB] border-blue-200',
    navy: 'bg-[#143352] text-white border-white/15',
    emerald: 'bg-emerald-50 text-emerald-700 border-emerald-200',
  };

  const dims = size === 'lg' ? 'h-12 w-12 text-sm' : 'h-8 w-8 text-xs';

  return (
    <span
      className={`inline-flex ${dims} items-center justify-center rounded-full border font-semibold shrink-0 ${colors[tone]}`}
    >
      {initials}
    </span>
  );
}
