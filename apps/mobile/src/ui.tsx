/** Small shared building blocks so every screen uses the product's theme tokens. */
import type { ReactNode } from 'react';
import {
  ActivityIndicator,
  Pressable,
  RefreshControl,
  ScrollView,
  StyleSheet,
  Text,
  TextInput,
  View,
  type TextInputProps,
} from 'react-native';
import { t, theme } from './product';

const c = theme.colors;

export function Screen({ children, refreshing, onRefresh }: { children: ReactNode; refreshing?: boolean; onRefresh?: () => void }) {
  return (
    <ScrollView
      style={{ backgroundColor: c.background }}
      contentContainerStyle={styles.page}
      keyboardShouldPersistTaps="handled"
      refreshControl={onRefresh ? <RefreshControl refreshing={refreshing ?? false} onRefresh={onRefresh} tintColor={c.primary} /> : undefined}
    >
      {children}
    </ScrollView>
  );
}

export function Title({ children }: { children: ReactNode }) {
  return <Text style={[styles.title, { color: c.primary }]}>{children}</Text>;
}

export function Muted({ children }: { children: ReactNode }) {
  return <Text style={{ color: c.muted, fontSize: 15 }}>{children}</Text>;
}

export function SectionTitle({ children }: { children: ReactNode }) {
  return <Text style={[styles.section, { color: c.text }]}>{children}</Text>;
}

export function Card({ children, accent }: { children: ReactNode; accent?: string }) {
  return (
    <View
      style={[
        styles.card,
        { backgroundColor: c.surface, borderRadius: theme.radius },
        accent ? { borderLeftWidth: 6, borderLeftColor: accent } : null,
      ]}
    >
      {children}
    </View>
  );
}

export function Button({
  label,
  onPress,
  disabled,
  busy,
  variant = 'primary',
}: {
  label: string;
  onPress: () => void;
  disabled?: boolean;
  busy?: boolean;
  variant?: 'primary' | 'secondary';
}) {
  const primary = variant === 'primary';
  return (
    <Pressable
      accessibilityRole="button"
      accessibilityState={{ disabled: disabled || busy, busy }}
      disabled={disabled || busy}
      onPress={onPress}
      style={({ pressed }) => [
        styles.button,
        {
          borderRadius: theme.radius,
          backgroundColor: primary ? c.primary : 'transparent',
          borderColor: c.primary,
          opacity: disabled ? 0.5 : pressed ? 0.8 : 1,
        },
      ]}
    >
      {busy ? (
        <ActivityIndicator color={primary ? c.onPrimary : c.primary} />
      ) : (
        <Text style={{ color: primary ? c.onPrimary : c.primary, fontWeight: '600', fontSize: 16 }}>{label}</Text>
      )}
    </Pressable>
  );
}

export function Field({ label, ...props }: TextInputProps & { label: string }) {
  return (
    <View style={{ gap: 4 }}>
      <Text style={{ color: c.text, fontWeight: '600' }}>{label}</Text>
      <TextInput
        accessibilityLabel={label}
        placeholderTextColor={c.muted}
        style={[styles.input, { borderRadius: theme.radius, borderColor: c.muted, color: c.text, backgroundColor: c.surface }]}
        {...props}
      />
    </View>
  );
}

export function Badge({ label, tone = 'primary' }: { label: string; tone?: 'primary' | 'accent' | 'muted' }) {
  const background = tone === 'primary' ? c.primary : tone === 'accent' ? c.accent : c.muted;
  return (
    <View style={[styles.badge, { backgroundColor: background, borderRadius: theme.radius }]}>
      <Text style={{ color: c.onPrimary, fontSize: 13, fontWeight: '600' }}>{label}</Text>
    </View>
  );
}

export function ErrorText({ children }: { children: ReactNode }) {
  return (
    <Text accessibilityRole="alert" style={{ color: c.danger }}>
      {children}
    </Text>
  );
}

export function Loading() {
  return (
    <View style={styles.center}>
      <ActivityIndicator color={c.primary} />
      <Muted>{t('common.loading')}</Muted>
    </View>
  );
}

export function LoadError({ onRetry }: { onRetry: () => void }) {
  return (
    <Card accent={c.danger}>
      <ErrorText>{t('common.offline')}</ErrorText>
      <Button label={t('common.retry')} variant="secondary" onPress={onRetry} />
    </Card>
  );
}

const styles = StyleSheet.create({
  page: { padding: 20, gap: 12 },
  title: { fontSize: 26, fontWeight: '700' },
  section: { fontSize: 18, fontWeight: '700', marginTop: 8 },
  card: { padding: 16, gap: 8 },
  button: { alignItems: 'center', justifyContent: 'center', paddingVertical: 12, minHeight: 48, borderWidth: 1 },
  input: { borderWidth: 1, paddingHorizontal: 12, paddingVertical: 10, fontSize: 16, minHeight: 48 },
  badge: { paddingHorizontal: 8, paddingVertical: 3, alignSelf: 'flex-start' },
  center: { alignItems: 'center', gap: 8, paddingVertical: 24 },
});
