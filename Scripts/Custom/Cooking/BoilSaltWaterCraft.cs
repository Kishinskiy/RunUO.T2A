using System;
using Server.Items;

namespace Server.Engines.Craft
{
	[CraftItemID( 0x1F9D )]
	public class BoilSaltWaterCraft : CustomCraft
	{
		private Pitcher m_Target;
		private int m_OriginalQuantity;

		public BoilSaltWaterCraft( Mobile from, CraftItem craftItem, CraftSystem craftSystem, Type typeRes, BaseTool tool, int quality )
			: base( from, craftItem, craftSystem, typeRes, tool, quality )
		{
		}

		private Pitcher FindSaltWaterPitcher()
		{
			Container pack = From.Backpack;

			if( pack == null )
				return null;

			Item[] items = pack.FindItemsByType( typeof( Pitcher ), true );

			for( int i = 0; i < items.Length; ++i )
			{
				Pitcher pitcher = items[i] as Pitcher;

				if( pitcher != null && !pitcher.Deleted && pitcher.Content == BeverageType.SaltWater && pitcher.Quantity > 0 )
					return pitcher;
			}

			return null;
		}

		public override void EndCraftAction()
		{
			m_Target = FindSaltWaterPitcher();
			m_OriginalQuantity = ( m_Target != null ) ? m_Target.Quantity : 0;

			CraftItem.CompleteCraft( Quality, false, From, CraftSystem, TypeRes, Tool, this );
		}

		public override Item CompleteCraft( out int message )
		{
			message = 0;

			if( m_Target == null || m_Target.Deleted || m_Target.RootParent != From || m_Target.Content != BeverageType.SaltWater )
				m_Target = FindSaltWaterPitcher();

			if( m_Target == null )
			{
				message = 1044253; // You don't have the components needed to make that.
				return null;
			}

			int quantity = m_Target.Quantity;

			if( m_OriginalQuantity > quantity && m_OriginalQuantity <= m_Target.MaxQuantity )
				quantity = m_OriginalQuantity;
			else if( quantity < m_Target.MaxQuantity )
				quantity += 1;

			m_Target.Content = BeverageType.Water;
			m_Target.Poison = null;
			m_Target.Poisoner = null;
			m_Target.Quantity = quantity;

			From.PlaySound( 0x57 );
			From.SendMessage( 0x35, "Вы вскипятили солёную воду — теперь в кувшине пресная вода." );

			return null;
		}
	}
}
