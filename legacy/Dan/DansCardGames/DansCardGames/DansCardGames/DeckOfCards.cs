using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework;

namespace DansCardGames
{
    public enum CardSuit
    {
        Clubs,
        Diamonds,
        Spades,
        Hearts,
    }

    public enum CardValue
    {
        Ace,
        Two,
        Three,
        Four,
        Five,
        Six,
        Seven,
        Eight,
        Nine,
        Ten,
        Jack,
        Queen,
        King
    }

    public class Card
    {
        public Card()
        {
            position.X = 0;
            position.Y = 0;
            texture = null;
            visable = true;
            aceHigh = false;
            zIndex = -1;
        }
        public CardSuit suit;
        public CardValue val;
        public Texture2D texture;
        public Vector2 position;
        
        bool visable;
        public bool Visable
        {
            get { return visable; }
            set { visable = value; }
        }

        int zIndex;
        public int ZIndex
        {
            get { return zIndex; }
            set { zIndex = value; }
        }

        bool aceHigh;
        public bool AceHigh
        {
            get { return aceHigh; }
            set { aceHigh = value; }
        }

        public int CardValue
        {
            get
            {
                if ((int)val >= 10)
                    return 10;
                else if ((int)val == 1)
                {
                    if (AceHigh)
                        return 11;
                    else
                        return 1;
                }
                else
                    return (int)val;
            }
        }

        public override string ToString()
        {
            return val.ToString() + " of " + suit.ToString();
        }
    }

    public class DeckOfCards
    {
        public Card[] Deck = new Card[52];
        int currentCard;

        public DeckOfCards()
        {
            ResetDeckValue(0, 2, 3, 1, true);
        }

        public void ResetDeckSuit()
        {
            currentCard = 0;

            for (int i = 0; i < 4; i++)
            {
                for (int o = 0; o < 13; o++)
                {
                    Card newCard = new Card();
                    newCard.suit = (CardSuit)i;
                    newCard.val = (CardValue)o;                    
                    Deck[currentCard] = newCard;
                    currentCard++;
                }
            }            
        }
        
        public void ResetDeckSuit(int suit1, int suit2, int suit3, int suit4)
        {
            currentCard = 0;

            for (int i = 0; i < 4; i++)
            {                
                for (int o = 0; o < 13; o++)
                {
                    Card newCard = new Card();
                    switch (i)
                    {
                        case 0:
                            newCard.suit = (CardSuit)suit1;
                            break;
                        case 1:
                            newCard.suit = (CardSuit)suit2;
                            break;
                        case 2:
                            newCard.suit = (CardSuit)suit3;
                            break;
                        case 3:
                            newCard.suit = (CardSuit)suit4;
                            break;
                        default:
                            newCard.suit = (CardSuit)i;
                            break;
                    }
                    newCard.val = (CardValue)o;
                    Deck[currentCard] = newCard;
                    currentCard++;
                }
            }
        }

        public void ResetDeckValue(bool acesHigh)
        {
            currentCard = 0;

            if (acesHigh)
            {
                for (int o = 13; o > 0; o--)
                {
                    for (int i = 0; i < 4; i++)
                    {
                        Card newCard = new Card();
                        newCard.suit = (CardSuit)i;
                        if (o == 13)
                            newCard.val = (CardValue)0;
                        else if (o == 0)
                            newCard.val = (CardValue)13;
                        else
                            newCard.val = (CardValue)o;
                        Deck[currentCard] = newCard;
                        currentCard++;
                    }
                }
            }
            else
            {
                for (int o = 0; o < 13; o++)
                {
                    for (int i = 0; i < 4; i++)
                    {
                        Card newCard = new Card();
                        newCard.suit = (CardSuit)i;
                        newCard.val = (CardValue)o;
                        Deck[currentCard] = newCard;
                        currentCard++;
                    }
                }
            }
        }

        public void ResetDeckValue(int suit1, int suit2, int suit3, int suit4, bool acesHigh)
        {
            currentCard = 0;

            if (acesHigh)
            {
                for (int o = 13; o > 0; o--)
                {
                    for (int i = 0; i < 4; i++)
                    {
                        Card newCard = new Card();
                        switch (i)
                        {
                            case 0:
                                newCard.suit = (CardSuit)suit1;
                                break;
                            case 1:
                                newCard.suit = (CardSuit)suit2;
                                break;
                            case 2:
                                newCard.suit = (CardSuit)suit3;
                                break;
                            case 3:
                                newCard.suit = (CardSuit)suit4;
                                break;
                            default:
                                newCard.suit = (CardSuit)i;
                                break;
                        }
                        if (o == 13)
                            newCard.val = (CardValue)0;
                        else if (o == 0)
                            newCard.val = (CardValue)13;
                        else
                            newCard.val = (CardValue)o;
                        Deck[currentCard] = newCard;
                        currentCard++;
                    }
                }
            }
            else
            {
                for (int o = 0; o > 13; o++)
                {
                    for (int i = 0; i < 4; i++)
                    {
                        Card newCard = new Card();
                        switch (i)
                        {
                            case 0:
                                newCard.suit = (CardSuit)suit1;
                                break;
                            case 1:
                                newCard.suit = (CardSuit)suit2;
                                break;
                            case 2:
                                newCard.suit = (CardSuit)suit3;
                                break;
                            case 3:
                                newCard.suit = (CardSuit)suit4;
                                break;
                            default:
                                newCard.suit = (CardSuit)i;
                                break;
                        }
                        newCard.val = (CardValue)o;
                        Deck[currentCard] = newCard;
                        currentCard++;
                    }
                }
            }
        }

        public void ShuffleDeck()
        {
            Random rndNum = new Random();

            for (int i = 0; i < 1000; i++)
            {
                Card tempCard = new Card();
                int randomNumber1 = rndNum.Next(52);
                int randomNumber2 = randomNumber1;

                tempCard = Deck[randomNumber1];

                while (randomNumber2 == randomNumber1)
                randomNumber2 = rndNum.Next(52);

                Deck[randomNumber1] = Deck[randomNumber2];
                Deck[randomNumber2] = tempCard;               
            }            
        }

        public Card DealCard()
        {
            currentCard++;
            if (currentCard > 51)
                currentCard = 0;

            return Deck[currentCard];
        }

    }
}
