import { Stack } from 'expo-router';
import { StatusBar } from 'expo-status-bar';
import { AuthProvider } from '../src/auth/AuthProvider';
import { t, theme } from '../src/product';

export default function RootLayout() {
  return (
    <AuthProvider>
      <StatusBar style="light" />
      <Stack
        screenOptions={{
          headerStyle: { backgroundColor: theme.colors.primary },
          headerTintColor: theme.colors.onPrimary,
          contentStyle: { backgroundColor: theme.colors.background },
        }}
      >
        <Stack.Screen name="(tabs)" options={{ headerShown: false }} />
        <Stack.Screen name="events/[id]" options={{ title: '' }} />
        <Stack.Screen name="content/[id]" options={{ title: '' }} />
        <Stack.Screen name="sign-in" options={{ presentation: 'modal', title: t('auth.title') }} />
      </Stack>
    </AuthProvider>
  );
}
