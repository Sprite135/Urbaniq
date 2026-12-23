import { afterEach, describe, expect, it, vi } from 'vitest';
import { cleanup, fireEvent, render, screen } from '@testing-library/react';
import { MemoryRouter, Route, Routes, useSearchParams } from 'react-router-dom';
import ProductDetailPage from './ProductDetailPage';

const mocks = vi.hoisted(() => ({
  dispatch: vi.fn(),
  product: { id: 'product', slug: 'test', productName: 'Producto de prueba', price: 589.99, discount: 0, quantity: 5, description: 'Prueba', specifications: { Memoria: '16 GB' }, categoryId: 1, images: [], imagesByColor: {}, variants: [{ id: 'variant', color: 'Default', size: 'Standard', quantity: 5 }], availableColors: ['Default'], availableSizes: ['Standard'] },
}));
vi.mock('react-redux', () => ({ useSelector: () => null, useDispatch: () => mocks.dispatch }));
vi.mock('./catalogApiSlice', () => ({ useGetProductBySlugQuery: () => ({ data: mocks.product }), useGetProductsByCategoryQuery: () => ({}), useGetReviewsQuery: () => ({}), useCreateReviewMutation: () => [vi.fn()] }));
vi.mock('@/features/cart/cartApiSlice', () => ({ useAddToCartMutation: () => [vi.fn(), { isLoading: false }] }));
vi.mock('@/features/wishlist/WishlistHeartButton', () => ({ default: () => null }));
vi.mock('./components/ProductCard', () => ({ default: () => null }));
afterEach(() => { cleanup(); vi.clearAllMocks(); });

describe('product purchase entry', () => {
  it('keeps cents visible and opens real login when a guest continues to buy', () => {
    vi.spyOn(window, 'scrollTo').mockImplementation(() => {});
    function Login() { const [params] = useSearchParams(); return <div>Acceso para {params.get('redirectTo')}</div>; }
    render(<MemoryRouter initialEntries={['/product/test']}><Routes><Route path="/product/:slug" element={<ProductDetailPage />} /><Route path="/login" element={<Login />} /></Routes></MemoryRouter>);
    expect(screen.getByText(/589\.99/)).toBeInTheDocument();
    expect(screen.getByRole('region', { name: 'Especificaciones técnicas' })).toHaveTextContent('Memoria');
    expect(screen.getByText('16 GB')).toBeInTheDocument();
    fireEvent.click(screen.getByRole('button', { name: 'Agregar al carrito' }));
    expect(mocks.dispatch).toHaveBeenCalledOnce();
    fireEvent.click(screen.getByRole('button', { name: 'Comprar ahora' }));
    expect(screen.getByText('Acceso para /checkout')).toBeInTheDocument();
  });
});
