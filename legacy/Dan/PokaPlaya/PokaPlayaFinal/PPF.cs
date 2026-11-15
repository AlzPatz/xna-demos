using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace PokaPlayaFinal
{
    //===========START OF THE DECK============

    //Enum creates a result for the suit and value 0 = clubs, 0 = ace

    public enum CardSuit
    {
        Clubs, Diamonds, Hearts, Spades
    }
    public enum CardValue
    {
        Ace, Two, Three, Four, Five, Six, Seven, Eight, Nine, Ten, Jack, Queen, King
    }


    /*
    CARD CREATION
    */
    //Instance of the suit and value enum are put into a single class
    public class CardObject
    {
        public CardSuit suit;
        public CardValue value;

        //CARD TEXT OUTPUT
        //Method for the text output of the cards
        public string CardString()
        {
            return string.Format("{0} of {1}", this.value.ToString(), this.suit.ToString());
        }

    }

    /*
    DECK CLASS
    */
    //Class for the Deck containing 52 values of the CardVar class which can be shuffled and dealt
    public class Deck
    {
        //A new array containing 52 spaces for cards
        public CardObject[] Cards = new CardObject[52];

        //currCard is an int that starts the deck at the first card when it rotates
        public int currCard;

        /*
        DECK CREATION
        */
        public Deck()
        {
            //Loop through the array and create the card objects
            for (int ctr = 0; ctr < 52; ctr++)
            {
                Cards[ctr] = new CardObject();
            }

            //Initialize the two elements of CardVar
            Cards[0].value = 0;
            Cards[0].suit = 0;

            //cardNo is used in the following loop to change the array number
            int cardNo = 0;


            //Runs a loop of 12 assigning card value, 3 times to assign suits
            //Suit assign
            for (int suitCtr = 0; suitCtr < 4; suitCtr++)
            {
                //Value assign
                for (int valueCtr = 0; valueCtr < 13; valueCtr++)
                {
                    Cards[cardNo].suit = (CardSuit)suitCtr;
                    Cards[cardNo].value = (CardValue)valueCtr;
                    cardNo++;
                }
            }
        }

        /*
        SHUFFLE THE DECK
        */
        //Method that randomizes the order of the Cards array        
        public void Shuffle()
        {
            //New random object and two ints for the shuffle and a temporary card
            Random rnd = new Random();
            int shuffle1 = 0;
            int shuffle2 = 0;
            CardObject buffCard = new CardObject();

            //Loop takes two random numbers and uses them to change card positions in the array
            //the temp card is used to hold a card inbetween loops
            for (int shufCtr = 0; shufCtr < 100; shufCtr++)
            {
                shuffle1 = rnd.Next(52);
                shuffle2 = rnd.Next(52);

                buffCard = Cards[shuffle1];
                Cards[shuffle1] = Cards[shuffle2];
                Cards[shuffle2] = buffCard;
            }

            //Make sure the deck starts at the first card
            currCard = 0;
        }

        /*
        DEAL A CARD
        */
        //When called Cards is returned and then 
        public CardObject DealCard()
        {
            currCard++;

            //When at the end of the pack return to the first card
            if (currCard > 51)
            {
                currCard = 0;

            }

            return (Cards[currCard]);
        }
    }

    //======END OF THE DECK========




    // ====================================================================================================


    public class PokerHands
    {
        //Array of bools displaying the best possible hand
        public bool[] bestHandBool;
        /*
         * 0=pair 
         * 1=two pair
         * 2=thee kind
         * 3=straight
         * 4=flush
         * 5=full house
         * 6=four kind
         * 7=straight         
         */

        //Bool array converted to ints
        public int bHBoolInt;

        //Card objects to hold winning cards
        public CardObject[] winningCards;
        public int winningCardCtr;

        //Bools to determine if an Ace in the hand is high
        public bool acesHigh;
        public bool acesHighStr;




        //HAND RANK METHOD

        //Main method that is called to rank the hands, takes the card array and number of cards from the main app
        public void HandRank(CardObject[] playersHand, CardObject[] communityCards, int noOfDealtCards)
        {
            //Merge the two card object arrays

            CardObject[] cardsOnTable = new CardObject[playersHand.Length + communityCards.Length];
            playersHand.CopyTo(cardsOnTable, 0);
            communityCards.CopyTo(cardsOnTable, playersHand.Length);


  



            //Set bools for each possible hand type
            bestHandBool = new bool[8];
            for (int ctr = 0; ctr < 8; ctr++)
            {
                bestHandBool[ctr] = false;
            }


            //Create 7 cards to hold the winning hand and counts their use
            winningCards = new CardObject[noOfDealtCards];
            for (int ctr = 0; ctr < noOfDealtCards; ctr++)
            {
                winningCards[ctr] = new CardObject();
                winningCards[ctr].suit = CardSuit.Clubs;
                winningCards[ctr].value = CardValue.Five;
            }
            //Keeps track of the winning cards used
            winningCardCtr = 0;

            //Ensure that aces arn't high when sorting the dealt cards into acesnding order
            acesHigh = false;
            cardsOnTable = this.CardSort(cardsOnTable, noOfDealtCards, acesHigh);


            //Start checking the dealt cards sent to hand rank

            //Check for pair
            this.PairCheck(cardsOnTable, noOfDealtCards);

            //If pair has been made check for two pair and threes
            if (bestHandBool[0])
            {
                this.TwoPairCheck(cardsOnTable, noOfDealtCards);
                this.ThreeKindCheck(cardsOnTable, noOfDealtCards);
            }

            //If youve made two pair and threes you made full house
            if (bestHandBool[1] && bestHandBool[2])
            {
                this.FullHouseCheck();
            }

            //If youve made threes check for fours
            if (bestHandBool[2])
            {
                this.FourKindCheck(cardsOnTable, noOfDealtCards);
            }

            //If five or more cards are on the table check for straight and flush
            if (noOfDealtCards > 4)
            {
                this.StraightCheck(cardsOnTable, noOfDealtCards);
                this.FlushCheck(cardsOnTable, noOfDealtCards);
            }

            //If youve made a straight and a flush check for straight flush
            if (bestHandBool[3] && bestHandBool[4])
            {
                this.StraightFlushCheck();
            }

            //Ensure aces are not high
            acesHigh = false;

            //Convert the collected bool data on the hands into ints
            bHBoolInt = -1;
            for (int ctr = 0; ctr < 8; ctr++)
            {
                if (bestHandBool[ctr])
                {
                    if (ctr > bHBoolInt)
                    {
                        bHBoolInt = ctr;
                    }
                }
            }

            //If youve made twopair, flush or an ace high straight aces are high
            if (bHBoolInt == 1 || bHBoolInt == 4 || acesHighStr)
                acesHigh = true;

            //Sort the winning cards into acesnding order
            this.winningCards = this.CardSort(this.winningCards, this.winningCardCtr, acesHigh);
        }




        //PAIR CHECK
        //Compare two cards if they match set them as the winning cards and pair to true

        public void PairCheck(CardObject[] pairChkCards, int numPairCards)
        {
            for (int ctr = 0; ctr < numPairCards - 1; ctr++)
            {
                for (int ctr2 = ctr + 1; ctr2 < numPairCards; ctr2++)
                {
                    if (pairChkCards[ctr].value == pairChkCards[ctr2].value)
                    {
                        winningCards[0] = pairChkCards[ctr];
                        winningCards[1] = pairChkCards[ctr2];
                        winningCardCtr = 2;
                        bestHandBool[0] = true;
                    }
                }
            }

        }

        //TWO PAIR CHECK
        //Compare the cards again, if they make a pair and arnt equal in value to winning cards 1 or 2 set them as winning cards 3 & 4 and two pair bool to true

        public void TwoPairCheck(CardObject[] twopairChkCards, int numTwopairCards)
        {
            for (int ctr = 0; ctr < numTwopairCards - 1; ctr++)
            {
                for (int ctr2 = ctr + 1; ctr2 < numTwopairCards; ctr2++)
                {
                    if (twopairChkCards[ctr].value != winningCards[0].value && twopairChkCards[ctr].value != winningCards[1].value && twopairChkCards[ctr2].value != winningCards[0].value && twopairChkCards[ctr2].value != winningCards[1].value)
                    {
                        if (twopairChkCards[ctr].value == twopairChkCards[ctr2].value)
                        {
                            winningCards[2] = twopairChkCards[ctr];
                            winningCards[3] = twopairChkCards[ctr2];
                            winningCardCtr = 4;
                            bestHandBool[1] = true;
                        }
                    }
                }
            }
        }


        //THREE KIND CHECK
        //Compare a cards value to the previous winning cards, if it has the same value but not suit 
        //add it to winning card 3 if only one pair exists and winning card 5 if two pairs exist

        public void ThreeKindCheck(CardObject[] threekindChkCards, int numThreeKindCards)
        {
            for (int ctr = 0; ctr < numThreeKindCards; ctr++)
            {
                if (threekindChkCards[ctr].value == winningCards[0].value && threekindChkCards[ctr].value == winningCards[1].value)
                {
                    if (threekindChkCards[ctr].suit != winningCards[0].suit && threekindChkCards[ctr].suit != winningCards[1].suit)
                    {
                        if (winningCardCtr == 4)
                        {
                            winningCards[4] = threekindChkCards[ctr];
                            winningCardCtr = 5;
                        }
                        if (winningCardCtr == 2)
                        {
                            winningCards[2] = threekindChkCards[ctr];
                            winningCardCtr = 3;
                        }

                        bestHandBool[2] = true;
                    }
                }
            }
        }

        //STRAIGHT CHECK
        //Compare the first and last values from a moving group of 5 to see if they are 4 apart
        //this also returns a bool value so it can be used to check a flush to see if its a straight flush
        public bool StraightCheck(CardObject[] strChkCards, int numStrCards)
        {
            bool strChk = false;
            int arrayTrim = 7 - numStrCards;
            bool check = false;

            for (int ctr = 0; ctr < 3 - arrayTrim; ctr++)
            {
                check = true;
                for (int ctr2 = 1; ctr2 < 5; ctr2++)
                {
                    if (!((strChkCards[4 + ctr].value - strChkCards[4 + ctr - ctr2].value) == ctr2))
                    {
                        check = false;
                    }
                    else
                    {
                        if (ctr2 == 4 && check)
                        {
                            bestHandBool[3] = true;
                            winningCardCtr = 5;
                            for (int ctr3 = 0; ctr3 < winningCardCtr; ctr3++)
                            {
                                this.winningCards[ctr3] = strChkCards[ctr + ctr3];
                            }
                        }
                    }
                }
                if (check)
                    strChk = true;
            }

            //If the King is the highest card see if there is an Ace
            if (winningCards[4].value == CardValue.King && strChk)
            {
                this.acesHighStr = false;
                for (int ctr3 = 0; ctr3 < numStrCards; ctr3++)
                {
                    if (strChkCards[ctr3].value == CardValue.Ace)
                    {
                        for (int ctr4 = 0; ctr4 < winningCardCtr - 1; ctr4++)
                        {
                            winningCards[ctr4] = winningCards[ctr4 + 1];
                        }
                        winningCards[4] = strChkCards[ctr3];
                        this.acesHighStr = true;
                    }
                }
            }
            return strChk;
        }


        //FLUSH CHECK
        //Count the collective amount of suits from the dealt cards and if they total more
        //than 5 set flush to true while making sure that the highest 5 cards are written to the winning cards array

        public void FlushCheck(CardObject[] flshChkCards, int numFlshCards)
        {
            int[] suitCtr = new int[4];
            for (int ctr = 0; ctr < 4; ctr++)
            {
                suitCtr[ctr] = 0;
            }
            for (int ctr = 0; ctr < numFlshCards; ctr++)
            {
                switch (flshChkCards[ctr].suit)
                {
                    case CardSuit.Clubs:
                        suitCtr[0] += 1;
                        break;
                    case CardSuit.Diamonds:
                        suitCtr[1] += 1;
                        break;
                    case CardSuit.Hearts:
                        suitCtr[2] += 1;
                        break;
                    case CardSuit.Spades:
                        suitCtr[3] += 1;
                        break;
                    default:
                        break;
                }
            }

            int ctr3 = 0;

            for (int ctr = 0; ctr < 4; ctr++)
            {
                if (suitCtr[ctr] > 4)
                {
                    acesHigh = true;
                    CardSort(winningCards, suitCtr[ctr], acesHigh);
                    for (int ctr2 = 0; ctr2 < numFlshCards; ctr2++)
                    {
                        if (flshChkCards[ctr2].suit == (CardSuit)ctr)
                        {
                            winningCards[ctr3] = flshChkCards[ctr2];
                            ctr3++;
                        }
                    }
                    if (suitCtr[ctr] > 5)
                    {
                        acesHigh = true;
                        CardSort(winningCards, suitCtr[ctr], acesHigh);
                        for (int ctr4 = 0; ctr4 < numFlshCards - suitCtr[ctr]; ctr4++)
                        {
                            for (int ctr5 = 0; ctr5 < winningCardCtr; ctr5++)
                            {
                                winningCards[ctr5] = winningCards[ctr5 + 1];
                            }
                        }
                    }
                    bestHandBool[4] = true;
                    winningCardCtr = 5;
                }
            }
        }


        //FULL HOUSE CHECK
        //If two pair and three kind is true you must have a flush

        public void FullHouseCheck()
        {
            if (winningCardCtr == 5)
                bestHandBool[5] = true;
        }


        //FOUR KIND CHECK
        //Compare the values of the winnig cards to the dealt cards to see if they match four times

        public void FourKindCheck(CardObject[] fourkindCheckCards, int numFourkindCards)
        {
            for (int ctr = 0; ctr < numFourkindCards - 1; ctr++)
            {
                for (int ctr2 = ctr + 1; ctr2 < numFourkindCards; ctr2++)
                {
                    if (fourkindCheckCards[ctr].value == winningCards[0].value && fourkindCheckCards[ctr].value == winningCards[1].value && fourkindCheckCards[ctr].value == winningCards[2].value)
                    {
                        if (fourkindCheckCards[ctr].suit != winningCards[0].suit && fourkindCheckCards[ctr].suit != winningCards[1].suit && fourkindCheckCards[ctr].suit != winningCards[2].suit)
                        {
                            winningCards[3] = fourkindCheckCards[ctr];
                            winningCardCtr = 4;
                            bestHandBool[6] = true;
                        }
                    }
                }

            }
        }

        //STRAIGHT FLUSH CHECK
        //If you have a flush and a straight, collect the flush hand into the winning cards array
        //and run it through the straight check to see if your flush is a straight flush

        public void StraightFlushCheck()
        {
            if (StraightCheck(winningCards, winningCardCtr))
                bestHandBool[7] = true;
        }



        //CARD SORTER
        //Sorts the cards into acesnding order, needs to know if aces are high or not
        public CardObject[] CardSort(CardObject[] cardArray, int noOfCards, bool aHigh)
        {
            bool startagain = false;
            CardObject buffCard1 = new CardObject();
            CardObject buffCard2 = new CardObject();
            noOfCards -= 1;

            do
            {
                startagain = false;

                for (int ctr = 0; ctr < noOfCards; ctr++)
                {
                    if (cardArray[ctr].value <= cardArray[ctr + 1].value)
                    {
                    }
                    else
                    {
                        buffCard1 = cardArray[ctr];
                        buffCard2 = cardArray[ctr + 1];
                        cardArray[ctr] = buffCard2;
                        cardArray[ctr + 1] = buffCard1;

                        startagain = true;
                    }
                }
            }
            while (startagain);
            if (aHigh)
            {
                for (int ctr = 0; ctr < noOfCards; ctr++)
                {
                    if (cardArray[0].value == 0)
                    {
                        buffCard1 = cardArray[0];
                        for (int ctr2 = 0; ctr2 < noOfCards; ctr2++)
                        {
                            buffCard2 = cardArray[ctr2 + 1];
                            cardArray[ctr2] = buffCard2;
                        }
                        cardArray[noOfCards] = buffCard1;
                    }
                }
            }
            return (cardArray);
        }


        //HAND COMPARISON
        //If more than one person is playing their hands will need to be compared to find a winner


        public int HandCompare(CardObject[] hand1, CardObject[] hand2, CardObject[] publicHand, int[] winningPlayerNumber)
        {
            int winningPlayer = -1;
            CardObject[] tempCards = new CardObject[4];

            for (int ctr = 0; ctr < winningPlayerNumber.Length - 1; ctr++)
            {
                for (int ctr2 = ctr + 1; ctr2 < winningPlayerNumber.Length; ctr2++)
                {
                    if (winningPlayerNumber[ctr] >= winningPlayerNumber[ctr2])
                    {
                        if (winningPlayerNumber[ctr] == winningPlayerNumber[ctr2])
                        {
                            switch (winningPlayerNumber[ctr])
                            {
                                case 0:
                                case 2:
                                case 6:
                                    HandRank(hand1, publicHand, (hand1.Length + publicHand.Length));
                                    tempCards[0] = winningCards[0];
                                    HandRank(hand2, publicHand, (hand2.Length + publicHand.Length));
                                    tempCards[1] = winningCards[0];
                                    if (tempCards[0].value == CardValue.Ace || tempCards[0].value > tempCards[1].value || tempCards[0].value == tempCards[1].value)
                                    {
                                        winningPlayer = ctr;
                                    }
                                    else
                                    {
                                        winningPlayer = ctr2;
                                    }
                                    break;
                                case 1:
                                case 5:
                                    HandRank(hand1, publicHand, (hand1.Length + publicHand.Length));
                                    tempCards[0] = winningCards[0];
                                    tempCards[1] = winningCards[2];
                                    HandRank(hand2, publicHand, (hand2.Length + publicHand.Length));
                                    tempCards[2] = winningCards[0];
                                    tempCards[3] = winningCards[2];
                                    if ((tempCards[1].value > tempCards[3].value) || (tempCards[1].value == CardValue.Ace && tempCards[3].value != CardValue.Ace))
                                    {
                                        winningPlayer = ctr;
                                    }
                                    if (tempCards[1].value == tempCards[3].value)
                                    {
                                        if ((tempCards[0].value > tempCards[2].value) || tempCards[0].value == tempCards[2].value || tempCards[0].value == tempCards[1].value || (tempCards[0].value == CardValue.Ace && tempCards[2].value != CardValue.Ace))
                                        {
                                            winningPlayer = ctr;
                                        }
                                    }
                                    else
                                    {
                                        winningPlayer = ctr2;
                                    }
                                    break;
                                case 3:
                                case 4:
                                case 7:
                                    HandRank(hand1, publicHand, (hand1.Length + publicHand.Length));
                                    tempCards[0] = winningCards[winningCardCtr];
                                    HandRank(hand2, publicHand, (hand2.Length + publicHand.Length));
                                    tempCards[1] = winningCards[winningCardCtr];
                                    if (tempCards[0].value == CardValue.Ace || tempCards[0].value > tempCards[1].value || tempCards[0].value == tempCards[1].value)
                                    {
                                        winningPlayer = ctr;
                                    }
                                    else
                                    {
                                        winningPlayer = ctr2;
                                    }
                                    break;
                            }
                        }
                        else
                        {
                            winningPlayer = ctr;
                        }
                    }
                }
            }
            if (winningPlayer == -1)
            {
                winningPlayer = winningPlayerNumber.Length - 1;
            }

            return winningPlayer;
        }



        //WINNING HAND STRINGS
        //Where the winning hands are written out

        public string bestHandString()
        {
            switch (bHBoolInt)
            {
                case 0:
                    return string.Format("A pair of {0}s", this.winningCards[0].value);
                case 1:
                    return string.Format("Two pairs, {0}s & {1}s", this.winningCards[2].value, this.winningCards[0].value);
                case 2:
                    return string.Format("Three of a kind, {0}s", this.winningCards[0].value);
                case 3:
                    return string.Format("{0} high straight", this.winningCards[4].value);
                case 4:
                    return string.Format("{0} high flush, in {1}", this.winningCards[4].value, this.winningCards[0].suit);
                case 5:
                    return string.Format("Full house, {0}s over {1}s", this.winningCards[2].value, this.winningCards[0].value);
                case 6:
                    return string.Format("Four of a kind, {0}s", this.winningCards[0].value);
                case 7:
                    return string.Format("{0} high straight flush, in {1}", this.winningCards[4].value, this.winningCards[4].suit);
                default:
                    return string.Format("High card");
            }
        }


    }




    public class Betting
    {
        public int bankBalance = 1000;
        public int currentBet = 0;
        public int houseEarnings = 0;
        public int winnings = 0;
        public bool enoughMoney = true;


        public void MakeBet()
        {
            if (currentBet <= bankBalance)
            {
                bankBalance -= currentBet;
                enoughMoney = true;
            }
            else
            {
                enoughMoney = false;
            }
        }

        public int CollectWinnings(int bestHandNumber, int timesBet)
        {
            currentBet = currentBet * timesBet;
            houseEarnings += currentBet;
            switch (bestHandNumber)
            {
                case 0:
                    winnings = currentBet * 2;
                    break;
                case 1:
                    winnings = currentBet * 3;
                    break;
                case 2:
                    winnings = currentBet * 4;
                    break;
                case 3:
                    winnings = currentBet * 6;
                    break;
                case 4:
                    winnings = currentBet * 9;
                    break;
                case 5:
                    winnings = currentBet * 25;
                    break;
                case 6:
                    winnings = currentBet * 50;
                    break;
                case 7:
                    winnings = currentBet * 250;
                    break;
                default:
                    break;
            }
            bankBalance += winnings;
            houseEarnings -= winnings;
            return winnings;
        }
    }









































    class PokerApp
    {
        public static Deck pokerDeck = new Deck();
        public static CardObject[] dealtCards;
        public static PokerHands getHand = new PokerHands();
        public static int numCardsDealt;
        public static Betting bettingAndBanking = new Betting();


        public static void Main(string[] args)
        {
            //Set the number of hands to be dealt
            int handsToDeal = 2;
            CardObject[] plyrHand = new CardObject[2];
            CardObject[] comHand = new CardObject[2];
            

            //Create community cards
            dealtCards = new CardObject[7];

            //Array to hold each players best hand rank
            //[0] is always the human player
            int[] eachPlayersHandRank = new int[handsToDeal];
            
            string[] handR = new string[4];
            bool startagain = false;

            bool startEverythingAgain = false;
            string buff;

            int betCtr;

            do
            {
                startEverythingAgain = false;
                bettingAndBanking.currentBet = 0;
                betCtr = 0;
                do
                {
                    try
                    {
                        startagain = false;
                        Console.SetWindowSize(40, 60);                        
                        Console.WriteLine("Current balance:£ {0} ", bettingAndBanking.bankBalance);
                        Console.WriteLine("House has earnt:£ {0}", bettingAndBanking.houseEarnings);
                        Console.WriteLine("\nEnter bet amount and press ENTER");
                        Console.Write("\n£ ");
                        bettingAndBanking.currentBet = Convert.ToInt32(Console.ReadLine());
                        bettingAndBanking.MakeBet();
                        betCtr++;

                        if (!bettingAndBanking.enoughMoney)
                        {
                            Console.WriteLine("\n**Insufficient funds to make that bet**\n");
                            startagain = true;
                        }
                    }
                    catch
                    {
                        Console.Clear();
                        startagain = true;
                    }
                }
                while (startagain);

                Console.Clear();
                startagain = false;
                pokerDeck.Shuffle();
                numCardsDealt = 0;


                Console.WriteLine("\nYOUR HAND");
                Console.WriteLine("======================");
                for (int ctr = 0; ctr < 2; ctr++)
                {
                    plyrHand[ctr] = pokerDeck.DealCard();
                    numCardsDealt++;
                    Console.WriteLine("{0}", plyrHand[ctr].CardString());

                }
                Console.WriteLine("======================\n\n");


                Console.WriteLine("THE FLOP");
                Console.WriteLine("======================");
                for (int ctr = 0; ctr < 5; ctr++)
                {
                    dealtCards[ctr] = pokerDeck.DealCard();
                    numCardsDealt++;
                    Console.WriteLine("{0}", dealtCards[ctr].CardString());
                }
                getHand.HandRank(plyrHand, dealtCards, numCardsDealt);
                Console.WriteLine("======================\n\n");


                Console.WriteLine("YOUR BEST HAND");
                Console.WriteLine("======================");
                Console.WriteLine("{0}", getHand.bestHandString());
                Console.WriteLine("======================\n");


                Console.WriteLine("Current balance:£ {0}",bettingAndBanking.bankBalance);
                Console.WriteLine("Current bet:£ {0}",bettingAndBanking.currentBet);
                Console.WriteLine("\nEnter F to FOLD or C to CALL");
                Console.Write("\nC or F ");
                buff = Console.ReadLine();
                if (buff == "C" || buff == "c")
                {
                    Console.Clear();
                    bettingAndBanking.MakeBet();
                    betCtr++;
                    
                    Console.WriteLine("\nYOUR HAND:");
                    Console.WriteLine("======================");
                    for (int ctr = 0; ctr < 2; ctr++)
                    {
                        Console.WriteLine("{0}", plyrHand[ctr].CardString());
                    }
                    Console.WriteLine("======================\n\n");


                    Console.WriteLine("THE FLOP");
                    Console.WriteLine("======================");
                    for (int ctr = 0; ctr < 5; ctr++)
                    {
                        Console.WriteLine("{0}", dealtCards[ctr].CardString());
                    }
                    Console.WriteLine("======================");


                    Console.WriteLine("THE TURN & RIVER");
                    Console.WriteLine("======================");
                    for (int ctr = 5; ctr < 7; ctr++)
                    {
                        dealtCards[ctr] = pokerDeck.DealCard();
                        numCardsDealt++;
                        Console.WriteLine("{0}", dealtCards[ctr].CardString());
                    }
                    getHand.HandRank(plyrHand,dealtCards,numCardsDealt);
                    eachPlayersHandRank[0] = getHand.bHBoolInt;

                    Console.WriteLine("======================\n\n");


                    Console.WriteLine("YOUR BEST HAND");
                    Console.WriteLine("======================");
                    Console.WriteLine("{0}", getHand.bestHandString());
                    Console.WriteLine("======================\n\n");

                    Console.WriteLine("DEALER SHOWS");
                    Console.WriteLine("======================");
                    for (int ctr = 0; ctr < 2; ctr++)
                    {
                        comHand[ctr] = pokerDeck.DealCard();
                        Console.WriteLine("{0}", comHand[ctr].CardString());
                    }
                    getHand.HandRank(comHand,dealtCards,numCardsDealt);
                    eachPlayersHandRank[1] = getHand.bHBoolInt;
                    Console.WriteLine("\n{0}", getHand.bestHandString());
                    Console.WriteLine("======================\n");


                    Console.WriteLine("\nWINNING HAND");
                    Console.WriteLine("======================");
                    for (int ctr = 0; ctr < getHand.winningCardCtr; ctr++)
                    {
                        Console.WriteLine("{0}", getHand.winningCards[ctr].CardString());
                    }
                    Console.WriteLine("======================");


                    if (getHand.HandCompare(plyrHand,comHand,dealtCards,eachPlayersHandRank) == 0)
                    {
                        Console.WriteLine("Player WINS £ {0}!!!", bettingAndBanking.CollectWinnings(eachPlayersHandRank[0],betCtr)); 
                    }
                    else
                    {
                        Console.WriteLine("Player LOOSES!!!");
                        bettingAndBanking.houseEarnings += bettingAndBanking.currentBet;
                    }
                    do
                    {
                        try
                        {
                            startagain = false;
                            Console.WriteLine("\nCurrent balance:£ {0} ", bettingAndBanking.bankBalance);
                            Console.WriteLine("\nAgain?? Y or N");
                            buff = Console.ReadLine();
                            if (buff == "Y" || buff == "y")
                            {
                                startEverythingAgain = true;
                                Console.Clear();
                            }
                            else
                            {
                                Console.Clear();
                            }
                        }
                        catch
                        {
                            startagain = true;
                        }
                    }
                    while (startagain);
                }
                else
                {
                    startEverythingAgain = true;
                    Console.Clear();
                }
            }
            while (startEverythingAgain && bettingAndBanking.bankBalance > 0);

            Console.Read();
        }
    }
}
    

