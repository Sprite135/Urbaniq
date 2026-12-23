import { Navigate, Outlet, useLocation } from 'react-router-dom';
import { useSelector } from 'react-redux';
import { selectCurrentUser, selectIsAuthenticated } from './authSlice';

const UserRoute = () => {
  const isAuthenticated = useSelector(selectIsAuthenticated);
  const user = useSelector(selectCurrentUser);
  const location = useLocation();

  if (!isAuthenticated) {
    return <Navigate to={`/login?redirectTo=${encodeURIComponent(location.pathname + location.search)}`} replace />;
  }

  if (user?.role === 'Admin') {
    const orderPath = /^\/orders(?:\/[a-f0-9-]+)?$/i.test(location.pathname);
    return <Navigate to={orderPath ? `/admin${location.pathname}${location.search}` : '/admin'} replace />;
  }

  return <Outlet />;
};

export default UserRoute;
