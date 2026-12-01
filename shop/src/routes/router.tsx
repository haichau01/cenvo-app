import { createBrowserRouter } from 'react-router'
import { ComingSoonPage } from '@/features/home/pages/ComingSoonPage'
import { HomePage } from '@/features/home/pages/HomePage'
import { ShopLayout } from './ShopLayout'

// Section pages load on demand: a customer opening the café menu doesn't download the appliance catalog.
export const router = createBrowserRouter([
  {
    Component: ShopLayout,
    children: [
      { index: true, Component: HomePage },
      { path: '/ca-phe', lazy: async () => ({ Component: (await import('@/features/cafe/pages/CafePage')).CafePage }) },
      { path: '/ca-phe/gio-hang', lazy: async () => ({ Component: (await import('@/features/cafe/pages/CartPage')).CartPage }) },
      { path: '/rua-xe', lazy: async () => ({ Component: (await import('@/features/wash/pages/WashPage')).WashPage }) },
      { path: '/gia-dung', lazy: async () => ({ Component: (await import('@/features/appliances/pages/AppliancesPage')).AppliancesPage }) },
      { path: '/gia-dung/:id', lazy: async () => ({ Component: (await import('@/features/appliances/pages/ProductPage')).ProductPage }) },
      { path: '/don', lazy: async () => ({ Component: (await import('@/features/orders/pages/MyOrdersPage')).MyOrdersPage }) },
      { path: '/don/:branchId/:token', lazy: async () => ({ Component: (await import('@/features/orders/pages/OrderPage')).OrderPage }) },
      { path: '*', element: <ComingSoonPage title="Không tìm thấy trang" /> },
    ],
  },
])
