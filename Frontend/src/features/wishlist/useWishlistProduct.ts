import { useMemo } from 'react';
import { useLocation, useNavigate } from 'react-router-dom';
import { useSelector } from 'react-redux';
import { toast } from 'react-toastify';
import type { RootState } from '@/app/store';
import {
  useAddToWishlistMutation,
  useGetWishlistQuery,
  useRemoveWishlistItemMutation,
} from './wishlistApiSlice';

export const useWishlistProduct = (productId: string | undefined) => {
  const navigate = useNavigate();
  const location = useLocation();
  const token = useSelector((state: RootState) => state.auth.token);

  const { data: wishlistData } = useGetWishlistQuery(
    { pageNumber: 1, pageSize: 100 },
    { skip: !token }
  );

  const [addToWishlist, { isLoading: isAdding }] = useAddToWishlistMutation();
  const [removeFromWishlist, { isLoading: isRemoving }] = useRemoveWishlistItemMutation();

  const wishlistItem = useMemo(
    () => wishlistData?.items?.find((item) => item.productId === productId),
    [wishlistData?.items, productId]
  );

  const isWishlisted = Boolean(wishlistItem);
  const isToggling = isAdding || isRemoving;

  const toggleWishlist = async () => {
    if (!productId) {
      return;
    }

    if (!token) {
      toast.info('Inicia sesión para guardar tus favoritos.');
      navigate(`/login?redirectTo=${encodeURIComponent(location.pathname + location.search)}`);
      return;
    }

    try {
      if (isWishlisted && wishlistItem) {
        await removeFromWishlist(wishlistItem.wishListId).unwrap();
        toast.success('Producto retirado de tus favoritos');
        return;
      }

      await addToWishlist(productId).unwrap();
      toast.success('Producto guardado en tus favoritos');
    } catch (error: unknown) {
      const apiError = error as { status?: number; data?: { message?: string } };
      if (apiError?.status === 401) {
        toast.info('Inicia sesión para guardar tus favoritos.');
        navigate(`/login?redirectTo=${encodeURIComponent(location.pathname + location.search)}`);
        return;
      }
      toast.error(apiError?.data?.message || 'No se pudieron actualizar tus favoritos');
    }
  };

  return { isWishlisted, isToggling, toggleWishlist };
};
