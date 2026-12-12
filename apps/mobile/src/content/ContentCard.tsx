import type { PublicContent } from '@commp/api-client';
import { router } from 'expo-router';
import * as WebBrowser from 'expo-web-browser';
import { Image, Pressable, Text, View } from 'react-native';
import { translateOptional } from '../i18n';
import { apiUrl, locale, t, theme } from '../product';
import { Button, Muted } from '../ui';
import { aspectRatio, mediaUrl, safeExternalUrl } from './logic';

/**
 * One canonical content item rendered for the app channel. Branding follows the
 * publishing unit (D-17): an AF item and a GEA item look different in the same feed.
 */
export function ContentCard({ item, full = false }: { item: PublicContent; full?: boolean }) {
  const image = item.image ? mediaUrl(apiUrl, item.image.url) : null;
  const cta = safeExternalUrl(item.ctaUrl);
  const isQuote = item.kind === 'DailyQuote' && item.quote;

  const body = (
    <View style={{ backgroundColor: theme.colors.surface, borderRadius: theme.radius, overflow: 'hidden' }}>
      <View style={{ backgroundColor: item.unit.primary, paddingHorizontal: 14, paddingVertical: 8, flexDirection: 'row', justifyContent: 'space-between' }}>
        <Text style={{ color: item.unit.onPrimary, fontWeight: '700' }}>{item.unit.name}</Text>
        <Text style={{ color: item.unit.accent, fontWeight: '600' }}>{translateOptional(locale, `kind.${item.kind}`, item.kind)}</Text>
      </View>

      {image && item.image && (
        <Image
          source={{ uri: image }}
          accessibilityLabel={item.image.altText}
          style={{ width: '100%', aspectRatio: aspectRatio(item.image.width, item.image.height), backgroundColor: theme.colors.background }}
          resizeMode="cover"
        />
      )}

      <View style={{ padding: 14, gap: 8 }}>
        {isQuote ? (
          <>
            <Text style={{ fontSize: 20, lineHeight: 28, fontStyle: 'italic', color: theme.colors.text }}>“{item.quote}”</Text>
            {item.quoteAuthor && <Text style={{ fontWeight: '700', color: item.unit.primary }}>— {item.quoteAuthor}</Text>}
          </>
        ) : (
          <Text style={{ fontSize: 18, fontWeight: '700', color: theme.colors.text }}>{item.title}</Text>
        )}
        {item.body && (
          <Text numberOfLines={full ? undefined : 4} style={{ fontSize: 15, lineHeight: 21, color: theme.colors.text }}>
            {item.body}
          </Text>
        )}
        {full && item.sourceCredit && (
          <Muted>
            {t('feed.source')}: {item.sourceCredit}
          </Muted>
        )}
        {full && item.image?.credit && (
          <Muted>
            {t('feed.credit')}: {item.image.credit}
          </Muted>
        )}
        {full && item.eventId && (
          <Button label={t('feed.toEvent')} onPress={() => router.push({ pathname: '/events/[id]', params: { id: item.eventId! } })} />
        )}
        {full && cta && (
          <Button label={item.ctaLabel ?? t('feed.readMore')} variant="secondary" onPress={() => void WebBrowser.openBrowserAsync(cta)} />
        )}
      </View>
    </View>
  );

  if (full) return body;
  return (
    <Pressable accessibilityRole="link" onPress={() => router.push({ pathname: '/content/[id]', params: { id: item.id } })}>
      {({ pressed }) => <View style={{ opacity: pressed ? 0.85 : 1 }}>{body}</View>}
    </Pressable>
  );
}
