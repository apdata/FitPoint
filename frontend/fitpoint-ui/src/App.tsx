import { createHashRouter, Navigate, RouterProvider } from 'react-router';
import { ErrorDisplay } from '@/components/common/error-display';
import { AppLayout } from '@/components/layout/app-layout';
import { ComposePage } from '@/features/compose/compose-page';
import { DashboardPage } from '@/features/dashboard/dashboard-page';
import { CredentialsPage } from '@/features/delivery-points/credentials-page';
import { DeliveryPointPage } from '@/features/delivery-points/delivery-point-page';
import { DeliveryPointsPage } from '@/features/delivery-points/delivery-points-page';
import { PortalPage } from '@/features/portal/portal-page';
import { KeyWizardPage } from '@/features/key-wizard/key-wizard-page';
import { InboxPage } from '@/features/inbox/inbox-page';
import { MessagePage } from '@/features/inbox/message-page';
import { BusinessMessagePage } from '@/features/message-types/business-message-page';
import { BusinessMessagesPage } from '@/features/message-types/business-messages-page';
import { CatalogsPage } from '@/features/message-types/catalogs-page';
import { MessageTypesPage } from '@/features/message-types/message-types-page';
import { SettingsPage } from '@/features/settings/settings-page';
import { SetupPage } from '@/features/setup/setup-page';
import { MissingTokenError } from '@/services/api-client';

// Hash-Router, da die Oberfläche mit relativer Basis (base './') ausgeliefert wird.
const router = createHashRouter([
  { path: '/setup', element: <SetupPage /> },
  {
    element: <AppLayout />,
    children: [
      { index: true, element: <DashboardPage /> },
      { path: 'inbox', element: <InboxPage /> },
      { path: 'inbox/:id', element: <MessagePage /> },
      { path: 'compose', element: <ComposePage /> },
      { path: 'compose/:id', element: <MessagePage /> },
      { path: 'delivery-points', element: <DeliveryPointsPage /> },
      { path: 'delivery-points/credentials', element: <CredentialsPage /> },
      { path: 'delivery-points/portal', element: <PortalPage /> },
      { path: 'delivery-points/wizard', element: <KeyWizardPage /> },
      { path: 'delivery-points/new', element: <DeliveryPointPage /> },
      { path: 'delivery-points/:id', element: <DeliveryPointPage /> },
      { path: 'message-types', element: <BusinessMessagesPage /> },
      { path: 'message-types/types', element: <MessageTypesPage /> },
      { path: 'message-types/catalogs', element: <CatalogsPage /> },
      { path: 'message-types/new', element: <BusinessMessagePage /> },
      { path: 'message-types/:id', element: <BusinessMessagePage /> },
      { path: 'settings', element: <SettingsPage /> },
    ],
  },
  { path: '*', element: <Navigate to="/" replace /> },
]);

export function App() {
  if (!window.fitpoint?.apiToken) {
    return (
      <div className="mx-auto max-w-xl p-10">
        <ErrorDisplay error={new MissingTokenError()} />
      </div>
    );
  }
  return <RouterProvider router={router} />;
}
