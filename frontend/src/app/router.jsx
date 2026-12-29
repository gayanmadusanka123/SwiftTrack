import { createBrowserRouter, Navigate} from 'react-router-dom'

import AuthPage from '../features/auth/pages/AuthPage'
import DashboardPage from '../features/dashboard/pages/DashboardPage'
import AdminOnlyRoute from '../features/wms/components/AdminOnlyRoute'
import WmsLayout from '../features/wms/layout/WmsLayout'
import WmsCategoriesPage from '../features/wms/pages/WmsCategoriesPage'
import WmsCameraSpecificationsPage from '../features/wms/pages/WmsCameraSpecificationsPage'
import WmsDashboardPage from '../features/wms/pages/WmsDashboardPage'
import WmsEquipmentModelsPage from '../features/wms/pages/WmsEquipmentModelsPage'
import WmsEquipmentUnitsPage from '../features/wms/pages/WmsEquipmentUnitsPage'
import WmsInspectionsPage from '../features/wms/pages/WmsInspectionsPage'
import WmsLensSpecificationsPage from '../features/wms/pages/WmsLensSpecificationsPage'
import WmsMaintenancePage from '../features/wms/pages/WmsMaintenancePage'
import WmsModulePage from '../features/wms/pages/WmsModulePage'
import WmsStorageLocationsPage from '../features/wms/pages/WmsStorageLocationsPage'
import WmsUnitLocationHistoryPage from '../features/wms/pages/WmsUnitLocationHistoryPage'
import BookingPage from '../features/bookings/pages/BookingPage'
import PaymentPage from '../features/bookings/pages/PaymentPage'

const router = createBrowserRouter([
    {
        path: '/',
        element: <Navigate to="/login" replace />,
    },
    {
        path: '/login',
        element: <AuthPage />,
    },
    {
        path: '/signup',
        element: <AuthPage />,
    },
    {
        path: '/dashboard',
        element: <DashboardPage />
    },
    {
        path: '/bookings',
        element: <BookingPage />
    },
    {
        path: '/payments',
        element: <PaymentPage />
    },
    {
        path: '/admin/dashboard',
        element: <AdminOnlyRoute />,
        children: [
            {
                element: <WmsLayout />,
                children: [
                    {
                        index: true,
                        element: <WmsDashboardPage />,
                    },
                    {
                        path: 'categories',
                        element: <WmsCategoriesPage />,
                    },
                    {
                        path: 'models',
                        element: <WmsEquipmentModelsPage />,
                    },
                    {
                        path: 'units',
                        element: <WmsEquipmentUnitsPage />,
                    },
                    {
                        path: 'cameras',
                        element: <WmsCameraSpecificationsPage />,
                    },
                    {
                        path: 'lenses',
                        element: <WmsLensSpecificationsPage />,
                    },
                    {
                        path: 'maintenance',
                        element: <WmsMaintenancePage />,
                    },
                    {
                        path: 'inspections',
                        element: <WmsInspectionsPage />,
                    },
                    {
                        path: 'storage',
                        element: <WmsStorageLocationsPage />,
                    },
                    {
                        path: 'location-history',
                        element: <WmsUnitLocationHistoryPage />,
                    },
                    {
                        path: ':moduleKey',
                        element: <WmsModulePage />,
                    },
                ],
            },
        ],
    },
    {
        path: '/admin/wms',
        element: <Navigate to="/admin/dashboard" replace />,
    },
    {
        path: '/admin/wms/dashboard',
        element: <Navigate to="/admin/dashboard" replace />,
    },
    {
        path: '/admin/wms/*',
        element: <Navigate to="/admin/dashboard" replace />,
    },
])

export default router