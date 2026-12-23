import { Link } from 'react-router-dom';
import { ArrowLeft, Compass } from 'lucide-react';
import { useAuth } from '../auth/AuthContext';
import { Button, Card } from '../components/ui';

export function NotFoundPage() {
  const { user } = useAuth();

  return (
    <div className="min-h-screen flex items-center justify-center bg-[#F4F6FA] p-6">
      <Card className="max-w-md w-full p-8 text-center space-y-4">
        <div className="mx-auto flex h-14 w-14 items-center justify-center rounded-2xl bg-blue-50 text-[#2563EB]">
          <Compass className="h-7 w-7" />
        </div>
        <div>
          <div className="font-mono text-xs font-semibold uppercase tracking-widest text-slate-400">
            Error 404
          </div>
          <h1 className="mt-1 text-2xl font-bold text-slate-900">Page not found</h1>
          <p className="mt-2 text-sm text-slate-500">
            The page you requested does not exist or may have moved.
          </p>
        </div>
        <div className="pt-2 flex justify-center gap-2.5">
          <Link to={user ? '/dashboard' : '/login'}>
            <Button>
              <ArrowLeft className="h-4 w-4" />
              {user ? 'Back to Dashboard' : 'Go to Sign In'}
            </Button>
          </Link>
        </div>
      </Card>
    </div>
  );
}
